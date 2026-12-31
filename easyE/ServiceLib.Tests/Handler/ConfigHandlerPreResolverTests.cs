using ServiceLib.Tests.CoreConfig;

namespace ServiceLib.Tests.Handler;

public class ConfigHandlerPreResolverTests
{
    [Test]
    public async Task AddBatchServers_PreResolvedEasytier_KeepsIdentityFields()
    {
        var profile = await ImportWithPreResolver(
            "easytier://testsecret123@localhost:11010?name=easylan&ip=10.144.144.3%2F24&hostname=player#player");

        await profile.Password.Should().BeEqualTo("testsecret123");
        await profile.GetProtocolExtra().EtNetworkName.Should().BeEqualTo("easylan");
        await profile.GetProtocolExtra().EtInterfaceAddress.Should().BeEqualTo("10.144.144.3/24");
        await profile.GetProtocolExtra().EtHostname.Should().BeEqualTo("player");
    }

    private static async Task<ProfileItem> ImportWithPreResolver(string shareLink)
    {
        var config = CoreConfigTestFactory.CreateConfig();
        CoreConfigTestFactory.BindAppManagerConfig(config);
        TestDatabase.Initialize();

        var subId = $"sub-pre-resolve-{Guid.NewGuid():N}";
        await SQLiteHelper.Instance.ReplaceAsync(new SubItem
        {
            Id = subId,
            Remarks = "sub",
            Url = "http://127.0.0.1/sub",
            // Resolved by the operating system, so the test needs no network access.
            PreResolver = "localhost",
        });

        var count = await ConfigDbHandler.AddBatchServers(shareLink, subId, true);
        var profiles = await ConfigDbQuery.ProfileItems(subId) ?? [];

        await count.Should().BeEqualTo(1);
        await profiles.Should().HaveCount(1);
        var profile = profiles[0];
        await Utils.IsIpAddress(profile.Address).Should().BeTrue();
        return profile;
    }
}
