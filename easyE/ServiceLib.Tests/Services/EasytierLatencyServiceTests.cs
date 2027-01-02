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
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("not json")]
    [Arguments("[]")]
    [Arguments("{}")]
    public async Task ParseHubLatency_InvalidInput_ReturnsMinusOne(string json)
    {
        await EasytierLatencyService.ParseHubLatencyMs(json).Should().BeEqualTo(-1);
    }
}
