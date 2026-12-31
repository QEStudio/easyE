using ServiceLib.Tests.CoreConfig;

namespace ServiceLib.Tests.Handler;

public class ConfigHandlerCustomSubscriptionTests
{
    private const string MuxUuid = "00000000-0000-0000-0000-000000000001";

    private const string FullXrayConfigs = """
        [
          {"remarks":"custom-1","inbounds":[{"tag":"socks","listen":"127.0.0.1","port":10808,"protocol":"socks","settings":{"auth":"noauth","udp":true}}],"outbounds":[{"tag":"proxy","protocol":"vless","settings":{"vnext":[{"address":"127.0.0.1","port":443,"users":[{"id":"00000000-0000-0000-0000-000000000001","encryption":"none"}]}]},"streamSettings":{"network":"tcp"}}],"routing":{"domainStrategy":"AsIs","rules":[]}},
          {"remarks":"custom-2","inbounds":[{"tag":"socks","listen":"127.0.0.1","port":10808,"protocol":"socks","settings":{"auth":"noauth","udp":true}}],"outbounds":[{"tag":"proxy","protocol":"vless","settings":{"vnext":[{"address":"127.0.0.1","port":443,"users":[{"id":"00000000-0000-0000-0000-000000000001","encryption":"none"}]}]},"streamSettings":{"network":"tcp"}}],"routing":{"domainStrategy":"AsIs","rules":[]}}
        ]
        """;

    [Test]
    public async Task AddBatchServers_FullConfigsFromSubscription_InheritSubscriptionPreSocksPort()
    {
        var config = CoreConfigTestFactory.CreateConfig();
        CoreConfigTestFactory.BindAppManagerConfig(config);
        TestDatabase.Initialize();

        var subId = $"sub-{Guid.NewGuid():N}";
        await SQLiteHelper.Instance.ReplaceAsync(new SubItem
        {
            Id = subId,
            Remarks = "sub",
            Url = "http://127.0.0.1/sub",
            PreSocksPort = 10808,
        });
        var oldProfile = CoreConfigTestFactory.CreateVmessNode(ECoreType.Xray, $"profile-{Guid.NewGuid():N}", "old");
        oldProfile.Subid = subId;
        oldProfile.IsSub = true;
        await SQLiteHelper.Instance.InsertAsync(oldProfile);

        var count = await ConfigDbHandler.AddBatchServers(FullXrayConfigs, subId, true);
        var profiles = await ConfigDbQuery.ProfileItems(subId) ?? [];

        await count.Should().BeEqualTo(2);
        await profiles.Should().HaveCount(2);
        await profiles.Any(profile => profile.IndexId == oldProfile.IndexId).Should().BeFalse();
        foreach (var profile in profiles)
        {
            await profile.ConfigType.Should().BeEqualTo(EConfigType.Custom);
            await profile.PreSocksPort.Should().BeEqualTo(10808);
        }
    }

    [Test]
    public async Task AddBatchServers_UnsuccessfulSubscriptionUpdate_PreservesExistingProfiles()
    {
        var config = CoreConfigTestFactory.CreateConfig();
        CoreConfigTestFactory.BindAppManagerConfig(config);
        TestDatabase.Initialize();

        var subId = $"sub-failed-{Guid.NewGuid():N}";
        await SQLiteHelper.Instance.ReplaceAsync(new SubItem
        {
            Id = subId,
            Remarks = "sub",
            Url = "http://127.0.0.1/sub",
        });

        var existing = CoreConfigTestFactory.CreateVmessNode(ECoreType.Xray, $"profile-{Guid.NewGuid():N}", "existing");
        existing.Subid = subId;
        existing.IsSub = true;
        await SQLiteHelper.Instance.InsertAsync(existing);

        var invalidSubscription = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("not a valid profile"));
        var count = await ConfigDbHandler.AddBatchServers(invalidSubscription, subId, true);
        var profiles = await ConfigDbQuery.ProfileItems(subId) ?? [];

        await (count < 1).Should().BeTrue();
        await profiles.Should().HaveCount(1);
        await profiles[0].IndexId.Should().BeEqualTo(existing.IndexId);
    }

    [Test]
    public async Task AddBatchServers_SubscriptionRefresh_UpdatesEasytierNode()
    {
        var config = CoreConfigTestFactory.CreateConfig();
        CoreConfigTestFactory.BindAppManagerConfig(config);
        TestDatabase.Initialize();

        var subId = $"sub-et-{Guid.NewGuid():N}";
        await SQLiteHelper.Instance.ReplaceAsync(new SubItem
        {
            Id = subId,
            Remarks = "sub",
            Url = "http://127.0.0.1/sub",
        });
        static string Link(string secret) =>
            $"easytier://{secret}@example.com:11010?name=easylan&ip=10.144.144.3%2F24&hostname=player#player";
        await ConfigDbHandler.AddBatchServers(Link("secret-one"), subId, true);
        var existing = (await ConfigDbQuery.ProfileItems(subId))!.Single();
        await existing.Password.Should().BeEqualTo("secret-one");

        var count = await ConfigDbHandler.AddBatchServers(Link("secret-two"), subId, true);
        var profiles = await ConfigDbQuery.ProfileItems(subId) ?? [];

        await count.Should().BeEqualTo(1);
        await profiles.Should().HaveCount(1);
        await profiles[0].ConfigType.Should().BeEqualTo(EConfigType.EasyTier);
        await profiles[0].Password.Should().BeEqualTo("secret-two");
        await profiles[0].GetProtocolExtra().EtNetworkName.Should().BeEqualTo("easylan");
    }
}
