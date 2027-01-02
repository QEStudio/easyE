using System.Text.Json;

namespace ServiceLib.Services;

/// <summary>
/// Measures EasyTier tunnel latency (RTT to the hub peer) by querying the
/// running easytier-core instance through easytier-cli.
///
/// The previous fallback measured HTTP time through the local socks5 listener;
/// for EasyTier that listener egresses directly when no exit node routes the
/// traffic, so the displayed "delay" stayed ~210ms even with the tunnel down
/// and said nothing about the tunnel itself.
/// </summary>
public static class EasytierLatencyService
{
    private static readonly string _tag = nameof(EasytierLatencyService);
    public const string DefaultRpcPortal = "127.0.0.1:15888";

    /// <summary>
    /// easytier-cli ships next to easytier-core (same bin/easytier folder in
    /// the packaged builds). Returns null when it is not bundled.
    /// </summary>
    public static string? GetCliPath()
    {
        try
        {
            var coreInfo = CoreInfoManager.Instance.GetCoreInfo(ECoreType.easytier);
            var coreFile = CoreInfoManager.Instance.GetCoreExecFile(coreInfo, out _);
            if (coreFile.IsNullOrEmpty())
            {
                return null;
            }
            var dir = Path.GetDirectoryName(coreFile);
            if (dir.IsNullOrEmpty())
            {
                return null;
            }
            var exeName = Utils.IsWindows() ? "easytier-cli.exe" : "easytier-cli";
            var path = Path.Combine(dir, exeName);
            return File.Exists(path) ? path : null;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            return null;
        }
    }

    /// <summary>
    /// One-shot hub latency query against an already running instance
    /// (main instance: default RPC portal; speedtest instance: private portal).
    /// Returns -1 when the tunnel/hub peer is not measurable.
    /// </summary>
    public static async Task<int> GetHubLatencyMsAsync(string? rpcPortal, CancellationToken ct = default)
    {
        var cli = GetCliPath();
        if (cli.IsNullOrEmpty())
        {
            return -1;
        }
        Process? proc = null;
        try
        {
            var psi = new ProcessStartInfo(cli)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("-p");
            psi.ArgumentList.Add(rpcPortal.IsNullOrEmpty() ? DefaultRpcPortal : rpcPortal);
            psi.ArgumentList.Add("-o");
            psi.ArgumentList.Add("json");
            psi.ArgumentList.Add("peer");
            psi.ArgumentList.Add("list");

            proc = Process.Start(psi);
            if (proc is null)
            {
                return -1;
            }
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);
            var stdout = await proc.StandardOutput.ReadToEndAsync(linkedCts.Token);
            await proc.WaitForExitAsync(linkedCts.Token);
            return ParseHubLatencyMs(stdout);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            return -1;
        }
        finally
        {
            proc?.Dispose();
        }
    }

    /// <summary>
    /// Polls until the hub peer reports a latency (a freshly started instance
    /// needs a moment to connect and sync its route table).
    /// </summary>
    public static async Task<int> GetHubLatencyWithRetryAsync(string? rpcPortal, int attempts = 12, int delayMs = 700,
        CancellationToken ct = default)
    {
        for (var i = 0; i < attempts; i++)
        {
            var ms = await GetHubLatencyMsAsync(rpcPortal, ct);
            if (ms > 0)
            {
                return ms;
            }
            if (i < attempts - 1)
            {
                await Task.Delay(delayMs, ct);
            }
        }
        return -1;
    }

    /// <summary>
    /// Parses `easytier-cli -o json peer list` output. The hub peer is the one
    /// named "easytier-server" (panel hubs); otherwise the lowest-latency
    /// non-local peer wins. lat_ms is a string ("-" when unknown).
    /// </summary>
    public static int ParseHubLatencyMs(string? json)
    {
        if (json.IsNullOrEmpty())
        {
            return -1;
        }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return -1;
            }
            int? best = null;
            int? hub = null;
            foreach (var peer in doc.RootElement.EnumerateArray())
            {
                var cost = peer.TryGetProperty("cost", out var costEl) ? costEl.GetString() : null;
                if (string.Equals(cost, "Local", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (!peer.TryGetProperty("lat_ms", out var latEl))
                {
                    continue;
                }
                var raw = latEl.ValueKind == JsonValueKind.Number
                    ? latEl.GetDouble()
                    : double.TryParse(latEl.GetString(), out var parsed) ? parsed : -1;
                if (raw <= 0)
                {
                    continue;
                }
                var ms = (int)Math.Round(raw);
                if (ms <= 0)
                {
                    ms = 1;
                }
                var hostname = peer.TryGetProperty("hostname", out var hostEl) ? hostEl.GetString() : null;
                if (string.Equals(hostname, "easytier-server", StringComparison.OrdinalIgnoreCase))
                {
                    hub = ms;
                }
                if (best is null || ms < best)
                {
                    best = ms;
                }
            }
            return hub ?? best ?? -1;
        }
        catch
        {
            return -1;
        }
    }
}
