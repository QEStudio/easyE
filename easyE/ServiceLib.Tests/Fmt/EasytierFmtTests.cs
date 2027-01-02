namespace ServiceLib.Tests.Fmt;

public class EasytierFmtTests
{
    [Test]
    public async Task ToUriEmitsServerInfoAndResolveReadsItBack()
    {
        var item = new ProfileItem
        {
            ConfigType = EConfigType.EasyTier,
            Remarks = "admin",
            Address = "223.112.227.130",
            Port = 36752,
            Password = "testsecret123",
        };
        item.SetProtocolExtra(new ProtocolExtraItem
        {
            EtNetworkName = "easylan",
            EtInterfaceAddress = "10.144.144.2/24",
            EtHostname = "admin",
            EtHubVirtualIP = "10.144.144.1",
            EtTcpPorts = "36752,11000-12000",
            EtUdpPorts = "36752",
        });

        var uri = EasytierFmt.ToUri(item);
        await uri.Should().NotBeNull();
        await uri!.Contains("hub=").Should().BeTrue();
        await uri.Contains("tcp=").Should().BeTrue();
        await uri.Contains("udp=").Should().BeTrue();

        var resolved = EasytierFmt.Resolve(uri, out _);
        await resolved.Should().NotBeNull();
        var extra = resolved!.GetProtocolExtra();
        await extra.EtNetworkName.Should().BeEqualTo("easylan");
        await extra.EtInterfaceAddress.Should().BeEqualTo("10.144.144.2/24");
        await extra.EtHubVirtualIP.Should().BeEqualTo("10.144.144.1");
        await extra.EtTcpPorts.Should().BeEqualTo("36752,11000-12000");
        await extra.EtUdpPorts.Should().BeEqualTo("36752");
    }
}
