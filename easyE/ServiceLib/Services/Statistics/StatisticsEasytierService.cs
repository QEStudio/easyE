namespace ServiceLib.Services.Statistics;

/// <summary>
/// Feeds the traffic columns (today/total up/down) for EasyTier nodes.
/// easytier-core has no stats API, so cumulative tunnel counters are read
/// from `easytier-cli peer list` (hub peer rx/tx) and reported as deltas,
/// mirroring StatisticsSingboxService.
/// </summary>
public class StatisticsEasytierService
{
    private readonly Config _config;
    private CancellationTokenSource? _cts;
    private readonly Func<ServerSpeedItem, Task>? _updateFunc;
    private static readonly string _tag = "StatisticsEasytierService";

    public StatisticsEasytierService(Config config, Func<ServerSpeedItem, Task> updateFunc)
    {
        _config = config;
        _updateFunc = updateFunc;

        Task.Run(Run);
    }

    public void Close()
    {
        try
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }
        catch (Exception ex)
        {
            Logging.SaveLog(_tag, ex);
        }
    }

    private async Task Run()
    {
        Close();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        (long Rx, long Tx)? last = null;

        while (!token.IsCancellationRequested)
        {
            try
            {
                if (!AppManager.Instance.IsRunningCore(ECoreType.easytier))
                {
                    last = null;
                    await Task.Delay(1000, token).ConfigureAwait(false);
                    continue;
                }

                var (rx, tx) = await EasytierLatencyService.GetHubTrafficAsync(null, token).ConfigureAwait(false);
                if (rx >= 0 && tx >= 0)
                {
                    if (last is not null)
                    {
                        // Counters reset when the core restarts: a smaller
                        // sample then counts as its own delta instead of going negative.
                        var down = rx >= last.Value.Rx ? rx - last.Value.Rx : rx;
                        var up = tx >= last.Value.Tx ? tx - last.Value.Tx : tx;
                        if ((up > 0 || down > 0) && _updateFunc != null)
                        {
                            await _updateFunc.Invoke(new ServerSpeedItem
                            {
                                ProxyUp = up / 1000,
                                ProxyDown = down / 1000,
                            }).ConfigureAwait(false);
                        }
                    }
                    last = (rx, tx);
                }

                await Task.Delay(1000, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                Logging.SaveLog(_tag, ex);
                try
                {
                    await Task.Delay(3000, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
