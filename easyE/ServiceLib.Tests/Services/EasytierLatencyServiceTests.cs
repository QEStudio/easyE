namespace ServiceLib.Tests.Services;

public class EasytierLatencyServiceTests
{
    [Test]
    public async Task ParseHubLatency_PrefersEasytierServerPeer()
    {
        var json = """
            [
              {"ipv4":"10.144.144.2","hostname":"admin","cost":"Local","lat_ms":"-"},
              {"ipv4":"10.144.144.5","hostname":"player","cost":"p2p","lat_ms":"12.4"},
              {"ipv4":"10.144.144.1","hostname":"easytier-server","cost":"p2p","lat_ms":"41.59"}
            ]
            """;
        await EasytierLatencyService.ParseHubLatencyMs(json).Should().BeEqualTo(42);
    }

    [Test]
    public async Task ParseHubLatency_FallsBackToLowestNonLocalPeer()
    {
        var json = """
            [
              {"ipv4":"10.144.144.2","hostname":"admin","cost":"Local","lat_ms":"-"},
              {"ipv4":"10.144.144.5","hostname":"player","cost":"p2p","lat_ms":"88.2"},
              {"ipv4":"10.144.144.9","hostname":"other","cost":"relay","lat_ms":"30.6"}
            ]
            """;
        await EasytierLatencyService.ParseHubLatencyMs(json).Should().BeEqualTo(31);
    }

    [Test]
    public async Task ParseHubLatency_AcceptsNumericLatMs()
    {
        var json = """[{"ipv4":"10.144.144.1","hostname":"easytier-server","cost":"p2p","lat_ms":73.51}]""";
        await EasytierLatencyService.ParseHubLatencyMs(json).Should().BeEqualTo(74);
    }

    [Test]
    public async Task ParseHubLatency_OnlyLocalPeer_ReturnsMinusOne()
    {
        var json = """[{"ipv4":"10.144.144.2","hostname":"admin","cost":"Local","lat_ms":"-"}]""";
        await EasytierLatencyService.ParseHubLatencyMs(json).Should().BeEqualTo(-1);
    }

    [Test]
    public async Task ParseHubTraffic_PrefersEasytierServerPeerCounters()
    {
        var json = """
            [
              {"ipv4":"10.144.144.2","hostname":"admin","cost":"Local","rx_bytes":"-","tx_bytes":"-"},
              {"ipv4":"10.144.144.5","hostname":"player","cost":"p2p","rx_bytes":"10 kB","tx_bytes":"20 kB"},
              {"ipv4":"10.144.144.1","hostname":"easytier-server","cost":"p2p","rx_bytes":"1.5 kB","tx_bytes":"512 B"}
            ]
            """;
        var (rx, tx) = EasytierLatencyService.ParseHubTraffic(json);
        await rx.Should().BeEqualTo(1536);
        await tx.Should().BeEqualTo(512);
    }

    [Test]
    [Arguments("512 B", 512)]
    [Arguments("1.88 kB", 1925)]
    [Arguments("2.3 MB", 2411724)]
    [Arguments("-", -1L)]
    [Arguments("", -1L)]
    public async Task ParseHumanBytes_KnownUnits(string value, long expected)
    {
        await EasytierLatencyService.ParseHumanBytes(value).Should().BeEqualTo(expected);
    }

    [Test]
    public async Task GetVirtualIp_StripsPrefix()
    {
        var item = new ProfileItem { ConfigType = EConfigType.EasyTier };
        item.SetProtocolExtra(new ProtocolExtraItem { EtInterfaceAddress = "10.144.144.2/24" });
        await EasytierLatencyService.GetVirtualIp(item).Should().BeEqualTo("10.144.144.2");
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("not json")]
    [Arguments("[]")]
    [Arguments("{}")]
    public async Task ParseHubLatency_InvalidInput_ReturnsMinusOne(string json)
    {
        await EasytierLatencyService.ParseHubLatencyMs(json).Should().BeEqualTo(-1);
    }

    [Test]
    public async Task ParseHubTraffic_InvalidInput_ReturnsMinusOne()
    {
        var (rx, tx) = EasytierLatencyService.ParseHubTraffic("[]");
        await rx.Should().BeEqualTo(-1);
        await tx.Should().BeEqualTo(-1);
    }
}
