namespace ServiceLib.Tests.Manager;

public class CoreInfoManagerTests
{
    [Test]
    public async Task DesktopUpdateMetadataDoesNotOfferManualOnlyLinuxArchitectures()
    {
        var app = new CoreInfoManager().GetCoreInfo(ECoreType.easyE)!;

        await app.GetLinuxDownloadUrl(Architecture.RiscV64).Should().BeNull();
        await app.GetLinuxDownloadUrl(Architecture.LoongArch64).Should().BeNull();
    }

    [Test]
    [Arguments(Architecture.X64, "easyE-linux-64.zip")]
    [Arguments(Architecture.Arm64, "easyE-linux-arm64.zip")]
    public async Task DesktopUpdateMetadataOffersTheExactLinuxArchive(Architecture architecture, string asset)
    {
        var app = new CoreInfoManager().GetCoreInfo(ECoreType.easyE)!;

        await app.GetLinuxDownloadUrl(architecture).Should().BeEqualTo($"https://github.com/QEStudio/easyE/releases/download/{{0}}/{asset}");
    }

    [Test]
    public async Task EasytierCoreUpdateMetadataIsOffered()
    {
        var manager = new CoreInfoManager();
        var core = manager.GetCoreInfo(ECoreType.easytier)!;

        await manager.IsCheckUpdateSupported(ECoreType.easytier).Should().BeTrue();
        await core.Url.Should().BeEqualTo("https://github.com/QEStudio/EasyTier/releases");
    }

    [Test]
    [Arguments(Architecture.X64, "easytier-linux-x86_64-{0}.zip")]
    [Arguments(Architecture.Arm64, "easytier-linux-aarch64-{0}.zip")]
    [Arguments(Architecture.RiscV64, "easytier-linux-riscv64-{0}.zip")]
    [Arguments(Architecture.LoongArch64, "easytier-linux-loongarch64-{0}.zip")]
    public async Task EasytierCoreUpdateMetadataOffersOfficialLinuxArchives(Architecture architecture, string asset)
    {
        var core = new CoreInfoManager().GetCoreInfo(ECoreType.easytier)!;

        await core.GetLinuxDownloadUrl(architecture)!.Split('/')[^1].Should().BeEqualTo(asset);
    }

    [Test]
    public async Task EasytierCoreUpdateMetadataOffersOfficialWindowsAndMacArchives()
    {
        var core = new CoreInfoManager().GetCoreInfo(ECoreType.easytier)!;

        await core.DownloadUrlWin64!.Split('/')[^1].Should().BeEqualTo("easytier-windows-x86_64-{0}.zip");
        await core.DownloadUrlWinArm64!.Split('/')[^1].Should().BeEqualTo("easytier-windows-arm64-{0}.zip");
        await core.DownloadUrlOSX64!.Split('/')[^1].Should().BeEqualTo("easytier-macos-x86_64-{0}.zip");
        await core.DownloadUrlOSXArm64!.Split('/')[^1].Should().BeEqualTo("easytier-macos-aarch64-{0}.zip");
    }

    [Test]
    [Arguments(ECoreType.Xray, "Xray-linux-riscv64.zip", "Xray-linux-loong64.zip")]
    [Arguments(ECoreType.mihomo, "mihomo-linux-riscv64-{0}.gz", "mihomo-linux-loong64-abi2-{0}.gz")]
    [Arguments(ECoreType.sing_box, "sing-box-{1}-linux-riscv64.tar.gz", "sing-box-{1}-linux-loong64.tar.gz")]
    public async Task CoreUpdateMetadataStillOffersLinuxArchitecturePackages(
        ECoreType type, string riscv64Asset, string loong64Asset)
    {
        var core = new CoreInfoManager().GetCoreInfo(type)!;

        await core.GetLinuxDownloadUrl(Architecture.RiscV64)!.Split('/')[^1].Should().BeEqualTo(riscv64Asset);
        await core.GetLinuxDownloadUrl(Architecture.LoongArch64)!.Split('/')[^1].Should().BeEqualTo(loong64Asset);
    }
}
