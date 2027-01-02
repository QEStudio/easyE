namespace ServiceLib.ViewModels;

public partial class OptionSettingViewModel : MyReactiveObject, ICloseable
{
    public event EventHandler? RequestClose;

    #region Core

    [Reactive] public partial int LocalPort { get; set; }

    #endregion Core

    #region UI

    [Reactive] public partial bool AutoRun { get; set; }
    [Reactive] public partial bool EnableStatistics { get; set; }
    [Reactive] public partial bool KeepOlderDedupl { get; set; }
    [Reactive] public partial bool DisplayRealTimeSpeed { get; set; }
    [Reactive] public partial bool EnableAutoAdjustMainLvColWidth { get; set; }
    [Reactive] public partial bool AutoHideStartup { get; set; }
    [Reactive] public partial bool Hide2TrayWhenClose { get; set; }
    [Reactive] public partial bool MacOSShowInDock { get; set; }
    [Reactive] public partial bool EnableDragDropSort { get; set; }
    [Reactive] public partial bool DoubleClick2Activate { get; set; }
    [Reactive] public partial string CurrentFontFamily { get; set; }
    [Reactive] public partial bool EnableHWA { get; set; }
    [Reactive] public partial int MainGirdOrientation { get; set; }

    #endregion UI

    #region SpeedTest

    [Reactive] public partial int SpeedTestTimeout { get; set; }
    [Reactive] public partial string SpeedTestUrl { get; set; }
    [Reactive] public partial string SpeedPingTestUrl { get; set; }
    [Reactive] public partial string UdpTestTarget { get; set; }
    [Reactive] public partial int MixedConcurrencyCount { get; set; }
    [Reactive] public partial string IPAPIUrl { get; set; }

    #endregion SpeedTest

    #region UI visibility

    [Reactive] public partial bool BlIsWindows { get; set; }
    [Reactive] public partial bool BlIsLinux { get; set; }
    [Reactive] public partial bool BlIsIsMacOS { get; set; }
    [Reactive] public partial bool BlIsNonWindows { get; set; }

    #endregion UI visibility

    #region System proxy

    [Reactive] public partial bool NotProxyLocalAddress { get; set; }
    [Reactive] public partial string SystemProxyAdvancedProtocol { get; set; }
    [Reactive] public partial string SystemProxyExceptions { get; set; }
    [Reactive] public partial string CustomSystemProxyPacPath { get; set; }
    [Reactive] public partial string CustomSystemProxyScriptPath { get; set; }

    #endregion System proxy

    public ReactiveCommand<RxVoid, RxVoid> SaveCmd { get; }

    public OptionSettingViewModel()
    {
        _config = ConfigTextHandler.Config;
        BlIsWindows = Utils.IsWindows();
        BlIsLinux = Utils.IsLinux();
        BlIsIsMacOS = Utils.IsMacOS();
        BlIsNonWindows = Utils.IsNonWindows();

        SaveCmd = ReactiveCommand.CreateFromTask(async () =>
        {
            await SaveSettingAsync();
        });

        _ = Init();
    }

    private async Task Init()
    {
        #region Core

        var inbound = _config.Inbound.First();
        LocalPort = inbound.LocalPort;

        #endregion Core

        #region UI

        AutoRun = _config.GuiItem.AutoRun;
        EnableStatistics = _config.GuiItem.EnableStatistics;
        DisplayRealTimeSpeed = _config.GuiItem.DisplayRealTimeSpeed;
        KeepOlderDedupl = _config.GuiItem.KeepOlderDedupl;
        EnableAutoAdjustMainLvColWidth = _config.UiItem.EnableAutoAdjustMainLvColWidth;
        AutoHideStartup = _config.UiItem.AutoHideStartup;
        Hide2TrayWhenClose = _config.UiItem.Hide2TrayWhenClose;
        MacOSShowInDock = _config.UiItem.MacOSShowInDock;
        EnableDragDropSort = _config.UiItem.EnableDragDropSort;
        DoubleClick2Activate = _config.UiItem.DoubleClick2Activate;
        CurrentFontFamily = _config.UiItem.CurrentFontFamily;
        EnableHWA = _config.GuiItem.EnableHWA;
        MainGirdOrientation = (int)_config.UiItem.MainGirdOrientation;

        #endregion UI

        #region SpeedTest

        SpeedTestTimeout = _config.SpeedTestItem.SpeedTestTimeout;
        SpeedTestUrl = _config.SpeedTestItem.SpeedTestUrl;
        MixedConcurrencyCount = _config.SpeedTestItem.MixedConcurrencyCount;
        SpeedPingTestUrl = _config.SpeedTestItem.SpeedPingTestUrl;
        UdpTestTarget = _config.SpeedTestItem.UdpTestTarget;
        IPAPIUrl = _config.SpeedTestItem.IPAPIUrl;

        #endregion SpeedTest

        #region System proxy

        NotProxyLocalAddress = _config.SystemProxyItem.NotProxyLocalAddress;
        SystemProxyAdvancedProtocol = _config.SystemProxyItem.SystemProxyAdvancedProtocol;
        SystemProxyExceptions = _config.SystemProxyItem.SystemProxyExceptions;
        CustomSystemProxyPacPath = _config.SystemProxyItem.CustomSystemProxyPacPath;
        CustomSystemProxyScriptPath = _config.SystemProxyItem.CustomSystemProxyScriptPath;

        #endregion System proxy

    }

    private async Task SaveSettingAsync()
    {
        if (LocalPort.ToString().IsNullOrEmpty() || !Utils.IsNumeric(LocalPort.ToString())
           || LocalPort <= 0 || LocalPort >= Global.MaxPort)
        {
            NoticeManager.Instance.Enqueue(ResUI.FillLocalListeningPort);
            return;
        }
        var needReboot = EnableStatistics != _config.GuiItem.EnableStatistics
                          || DisplayRealTimeSpeed != _config.GuiItem.DisplayRealTimeSpeed
                        || EnableDragDropSort != _config.UiItem.EnableDragDropSort
                        || EnableHWA != _config.GuiItem.EnableHWA
                        || CurrentFontFamily != _config.UiItem.CurrentFontFamily;

        //Core
        var inbound = _config.Inbound.First();
        inbound.LocalPort = LocalPort;
        if (_config.Inbound.Count > 1)
        {
            _config.Inbound.RemoveAt(1);
        }
        _config.GuiItem.AutoRun = AutoRun;
        _config.GuiItem.EnableStatistics = EnableStatistics;
        _config.GuiItem.DisplayRealTimeSpeed = DisplayRealTimeSpeed;
        _config.GuiItem.KeepOlderDedupl = KeepOlderDedupl;
        _config.UiItem.EnableAutoAdjustMainLvColWidth = EnableAutoAdjustMainLvColWidth;
        _config.UiItem.AutoHideStartup = AutoHideStartup;
        _config.UiItem.Hide2TrayWhenClose = Hide2TrayWhenClose;
        _config.UiItem.MacOSShowInDock = MacOSShowInDock;
        _config.UiItem.EnableDragDropSort = EnableDragDropSort;
        _config.UiItem.DoubleClick2Activate = DoubleClick2Activate;
        _config.UiItem.CurrentFontFamily = CurrentFontFamily;
        _config.GuiItem.EnableHWA = EnableHWA;
        _config.UiItem.MainGirdOrientation = (EGirdOrientation)MainGirdOrientation;

        // SpeedTest
        _config.SpeedTestItem.SpeedTestTimeout = SpeedTestTimeout;
        _config.SpeedTestItem.MixedConcurrencyCount = MixedConcurrencyCount;
        _config.SpeedTestItem.SpeedTestUrl = SpeedTestUrl;
        _config.SpeedTestItem.SpeedPingTestUrl = SpeedPingTestUrl;
        _config.SpeedTestItem.UdpTestTarget = UdpTestTarget;
        _config.SpeedTestItem.IPAPIUrl = IPAPIUrl;

        //systemProxy
        _config.SystemProxyItem.SystemProxyExceptions = SystemProxyExceptions;
        _config.SystemProxyItem.NotProxyLocalAddress = NotProxyLocalAddress;
        _config.SystemProxyItem.SystemProxyAdvancedProtocol = SystemProxyAdvancedProtocol;
        _config.SystemProxyItem.CustomSystemProxyPacPath = CustomSystemProxyPacPath;
        _config.SystemProxyItem.CustomSystemProxyScriptPath = CustomSystemProxyScriptPath;

        if (await ConfigTextHandler.SaveConfig() == 0)
        {
            await AutoStartupHandler.UpdateTask(_config);
            AppManager.Instance.Reset();

            NoticeManager.Instance.Enqueue(needReboot ? ResUI.NeedRebootTips : ResUI.OperationSuccess);
            RequestClose?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
        }
    }
}
