namespace ServiceLib.Tests.CoreConfig;

public class EasytierCoreConfigTests
{
    private static ProfileItem CreateEasytierNode()
    {
        var item = new ProfileItem
        {
            ConfigType = EConfigType.EasyTier,
            Remarks = "player@default",
            Address = "203.0.113.9",
            Port = 11010,
            Password = "testsecret123",
            CoreType = ECoreType.easytier,
        };
        item.SetProtocolExtra(new ProtocolExtraItem
        {
            EtNetworkName = "easylan",
            EtInterfaceAddress = "10.144.144.3/24",
            EtHostname = "player",
        });
        return item;
    }

    private static RetResult Generate(bool tunEnabled)
    {
        var context = new CoreConfigContext
        {
            Node = CreateEasytierNode(),
            RunCoreType = ECoreType.easytier,
            IsTunEnabled = tunEnabled,
        };
        return new CoreConfigEasytierService(context).GenerateClientConfigContent();
    }

    [Test]
    public async Task GenerateClientConfig_TunEnabled_ShouldUseEasytierTun()
    {
        var result = Generate(true);
        var toml = result.Data?.ToString() ?? string.Empty;

        await result.Success.Should().BeTrue();
        await toml.Contains("no_tun = false").Should().BeTrue();
        await toml.Contains("network_name = \"easylan\"").Should().BeTrue();
        await toml.Contains("network_secret = \"testsecret123\"").Should().BeTrue();
        await toml.Contains("uri = \"udp://203.0.113.9:11010\"").Should().BeTrue();
        await toml.Contains("ipv4 = \"10.144.144.3/24\"").Should().BeTrue();
        await toml.Contains("listeners = []").Should().BeTrue();
        await toml.Contains("hostname = \"player\"").Should().BeTrue();
        // DMP device mode: per-device secret proof needs the Noise secure handshake on.
        await toml.Contains("[secure_mode]").Should().BeTrue();
        await toml.Contains("enabled = true").Should().BeTrue();
    }

    [Test]
    public async Task GenerateClientConfig_TunDisabled_ShouldUseNoTunMode()
    {
        var result = Generate(false);
        var toml = result.Data?.ToString() ?? string.Empty;

        await result.Success.Should().BeTrue();
        await toml.Contains("no_tun = true").Should().BeTrue();
    }

    [Test]
    public async Task GenerateClientConfig_MissingIdentity_ShouldFail()
    {
        var node = CreateEasytierNode();
        node.SetProtocolExtra(node.GetProtocolExtra() with { EtInterfaceAddress = null });
        var context = new CoreConfigContext
        {
            Node = node,
            RunCoreType = ECoreType.easytier,
            IsTunEnabled = true,
        };

        var result = new CoreConfigEasytierService(context).GenerateClientConfigContent();

        await result.Success.Should().BeFalse();
    }

    [Test]
    public async Task GenerateClientConfig_ExitNode_ShouldEnableExitNode()
    {
        var node = CreateEasytierNode();
        node.SetProtocolExtra(node.GetProtocolExtra() with { EtExitNode = true });
        var context = new CoreConfigContext
        {
            Node = node,
            RunCoreType = ECoreType.easytier,
            IsTunEnabled = true,
        };

        var result = new CoreConfigEasytierService(context).GenerateClientConfigContent();
        var toml = result.Data?.ToString() ?? string.Empty;

        await result.Success.Should().BeTrue();
        await toml.Contains("enable_exit_node = true").Should().BeTrue();
    }

    [Test]
    public async Task GenerateClientConfig_TunEnabled_ShouldBindDevice()
    {
        var result = Generate(true);
        var toml = result.Data?.ToString() ?? string.Empty;

        await result.Success.Should().BeTrue();
        await toml.Contains("bind_device = true").Should().BeTrue();
    }
}
