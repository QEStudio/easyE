using ServiceLib.Tests.CoreConfig;

namespace ServiceLib.Tests.Handler;

/// <summary>
/// DMP easytier subscription payloads (single-device and group) as rendered by the
/// DMP server (easytier.RenderEasytierShareURI + base64): a single subscription is
/// one easytier:// line; a group subscription is one line per enabled device, and
/// each line must import as its own separate node.
/// </summary>
public class EasytierSubscriptionImportTests
{
    // easytier://testsecret123@203.0.113.9:11010?name=easylan&ip=10.144.144.3%2F24&hostname=player#player
    private const string SinglePayload =
        "ZWFzeXRpZXI6Ly90ZXN0c2VjcmV0MTIzQDIwMy4wLjExMy45OjExMDEwP25hbWU9ZWFzeWxhbiZpcD0xMC4xNDQuMTQ0LjMlMkYyNCZob3N0bmFtZT1wbGF5ZXIjcGxheWVyCg==";

    // group: player(.3) + alice(.4) + roomp(.5) lines, same network secret, distinct identities
    private const string GroupPayload =
        "ZWFzeXRpZXI6Ly90ZXN0c2VjcmV0MTIzQDIwMy4wLjExMy45OjExMDEwP25hbWU9ZWFzeWxhbiZpcD0xMC4xNDQuMTQ0LjMlMkYyNCZob3N0bmFtZT1wbGF5ZXIjcGxheWVyCmVhc3l0aWVyOi8vdGVzdHNlY3JldDEyM0AyMDMuMC4xMTMuOToxMTAxMD9uYW1lPWVhc3lsYW4maXA9MTAuMTQ0LjE0NC40JTJGMjQmaG9zdG5hbWU9YWxpY2UjYWxpY2UlNDBkZWZhdWx0CmVhc3l0aWVyOi8vdGVzdHNlY3JldDEyM0AyMDMuMC4xMTMuOToxMTAxMD9uYW1lPWVhc3lsYW4maXA9MTAuMTQ0LjE0NC41JTJGMjQmaG9zdG5hbWU9cm9vbXAjcm9vbXAlNDByb29tLTUK";

    private static async Task<string> SeedSubAsync(string remarks)
    {
        var subId = $"sub-{Guid.NewGuid():N}";
        await SQLiteHelper.Instance.ReplaceAsync(new SubItem
        {
            Id = subId,
            Remarks = remarks,
            Url = "http://127.0.0.1/sub",
        });
        return subId;
    }

    private static void InitDb()
    {
        var config = CoreConfigTestFactory.CreateConfig();
        CoreConfigTestFactory.BindAppManagerConfig(config);
        TestDatabase.Initialize();
    }

    [Test]
    public async Task AddBatchServers_SingleEasytierSubscription_ImportsOneNode()
    {
        InitDb();
        var subId = await SeedSubAsync("device-player");

        var count = await ConfigDbHandler.AddBatchServers(SinglePayload, subId, true);
        var profiles = await ConfigDbQuery.ProfileItems(subId) ?? [];

        await count.Should().BeEqualTo(1);
        await profiles.Should().HaveCount(1);
        var node = profiles[0];
        await node.ConfigType.Should().BeEqualTo(EConfigType.EasyTier);
        await node.Remarks.Should().BeEqualTo("player");
        await node.Address.Should().BeEqualTo("203.0.113.9");
        await node.Port.Should().BeEqualTo(11010);
        await node.GetProtocolExtra().EtHostname.Should().BeEqualTo("player");
        await node.GetProtocolExtra().EtInterfaceAddress.Should().BeEqualTo("10.144.144.3/24");
    }

    [Test]
    public async Task AddBatchServers_GroupEasytierSubscription_ImportsSeparateNodePerDevice()
    {
        InitDb();
        var subId = await SeedSubAsync("group-default");

        var count = await ConfigDbHandler.AddBatchServers(GroupPayload, subId, true);
        var profiles = await ConfigDbQuery.ProfileItems(subId) ?? [];

        await count.Should().BeEqualTo(3);
        await profiles.Should().HaveCount(3);

        var expected = new Dictionary<string, string>
        {
            ["player"] = "10.144.144.3/24",
            ["alice"] = "10.144.144.4/24",
            ["roomp"] = "10.144.144.5/24",
        };
        var seen = new HashSet<string>();
        foreach (var node in profiles)
        {
            await node.ConfigType.Should().BeEqualTo(EConfigType.EasyTier);
            var extra = node.GetProtocolExtra();
            var hostname = extra.EtHostname ?? string.Empty;
            await expected.ContainsKey(hostname).Should().BeTrue();
            await extra.EtInterfaceAddress.Should().BeEqualTo(expected[hostname]);
            seen.Add(hostname);
        }
        await seen.Should().HaveCount(3);
    }
}
