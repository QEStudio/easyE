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
        return ParseHubLatencyMs(await RunPeerListJsonAsync(rpcPortal, ct));
    }

    private static async Task<string?> RunPeerListJsonAsync(string? rpcPortal, CancellationToken ct)
    {
        var cli = GetCliPath();
        if (cli.IsNullOrEmpty())
        {
            return null;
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
                return null;
            }
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);
            var stdout = await proc.StandardOutput.ReadToEndAsync(linkedCts.Token);
            await proc.WaitForExitAsync(linkedCts.Token);
            return stdout;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
            return null;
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
    /// Cumulative tunnel byte counters (received from / sent to the hub peer)
    /// from `peer list`. Returns (-1,-1) when no peer is measurable.
    /// </summary>
    public static async Task<(long Rx, long Tx)> GetHubTrafficAsync(string? rpcPortal, CancellationToken ct = default)
    {
        return ParseHubTraffic(await RunPeerListJsonAsync(rpcPortal, ct));
    }

    public static (long Rx, long Tx) ParseHubTraffic(string? json)
    {
        if (json.IsNullOrEmpty())
        {
            return (-1, -1);
        }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return (-1, -1);
            }
            (long Rx, long Tx)? hub = null;
            (long Rx, long Tx)? first = null;
            foreach (var peer in doc.RootElement.EnumerateArray())
            {
                var cost = peer.TryGetProperty("cost", out var costEl) ? costEl.GetString() : null;
                if (string.Equals(cost, "Local", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                var rx = peer.TryGetProperty("rx_bytes", out var rxEl) ? ParseHumanBytes(rxEl) : -1;
                var tx = peer.TryGetProperty("tx_bytes", out var txEl) ? ParseHumanBytes(txEl) : -1;
                if (rx < 0 || tx < 0)
                {
                    continue;
                }
                first ??= (rx, tx);
                var hostname = peer.TryGetProperty("hostname", out var hostEl) ? hostEl.GetString() : null;
                if (string.Equals(hostname, "easytier-server", StringComparison.OrdinalIgnoreCase))
                {
                    hub = (rx, tx);
                }
            }
            return hub ?? first ?? (-1, -1);
        }
        catch
        {
            return (-1, -1);
        }
    }

    /// <summary>
    /// easytier-cli renders byte counters humanized, e.g. "1.88 kB", "512 B",
    /// "2.3 MB" ("-" when unknown). Returns -1 for unparsable values.
    /// </summary>
    public static long ParseHumanBytes(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number)
        {
            return element.TryGetInt64(out var n) ? n : (long)element.GetDouble();
        }
        return ParseHumanBytes(element.ValueKind == JsonValueKind.String ? element.GetString() : null);
    }

    public static long ParseHumanBytes(string? value)
    {
        if (value.IsNullOrEmpty())
        {
            return -1;
        }
        var s = value.TrimEx();
        if (s == "-")
        {
            return -1;
        }
        var i = 0;
        while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.'))
        {
            i++;
        }
        if (i == 0 || !double.TryParse(s[..i], out var num))
        {
            return -1;
        }
        var unit = s[i..].TrimEx().ToLowerInvariant();
        var multiplier = unit switch
        {
            "" or "b" => 1d,
            "kb" or "k" or "kib" => 1024d,
            "mb" or "m" or "mib" => 1024d * 1024,
            "gb" or "g" or "gib" => 1024d * 1024 * 1024,
            "tb" or "t" or "tib" => 1024d * 1024 * 1024 * 1024,
            _ => -1d,
        };
        return multiplier < 0 ? -1 : (long)(num * multiplier);
    }

    /// <summary>
    /// The node's virtual (tunnel) IPv4 without prefix, for display in the
    /// IP info column. Empty when the node has no interface address.
    /// </summary>
    public static string GetVirtualIp(ProfileItem? item)
    {
        try
        {
            var addr = item?.GetProtocolExtra()?.EtInterfaceAddress?.TrimEx();
            if (addr.IsNullOrEmpty())
            {
                return string.Empty;
            }
            return addr.Split('/')[0].TrimEx();
        }
        catch
        {
            return string.Empty;
        }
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
