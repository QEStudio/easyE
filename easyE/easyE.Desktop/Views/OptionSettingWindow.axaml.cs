using easyE.Desktop.Base;
using easyE.Desktop.Common;

namespace easyE.Desktop.Views;

public partial class OptionSettingWindow : WindowBase<OptionSettingViewModel>
{
    private static Config _config;

    public OptionSettingWindow()
    {
        InitializeComponent();

        Loaded += Window_Loaded;
        btnCancel.Click += (s, e) => Close();
        _config = ConfigTextHandler.Config;
    }

    private async Task InitSettingFont()
    {
        var lstFonts = await GetFonts();

        lstFonts.Add(string.Empty);
        cmbcurrentFontFamily.ItemsSource = lstFonts;
    }

    private async Task<List<string>> GetFonts()
    {
        await Task.CompletedTask;

        var lstFonts = new List<string>();
        try
        {
            var lst = FontManager.Current.SystemFonts
                .Select(t => t.Name)
                .Append(GetDefaultFontFamilyName())
                .Where(IsInstalledFontFamilyName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(t => t)
                .ToList();
            return lst;
        }
        catch (Exception ex)
        {
            Logging.SaveLog("GetFonts", ex);
        }
        return lstFonts;
    }

    private static string GetDefaultFontFamilyName() => "Noto Sans SC";

    private static bool IsInstalledFontFamilyName(string fontFamilyName)
    {
        return fontFamilyName.IsNotEmpty()
               && !IsCssFontFamilyAlias(fontFamilyName);
    }

    private static bool IsCssFontFamilyAlias(string fontFamilyName)
    {
        return fontFamilyName.StartsWith("-", StringComparison.Ordinal)
               || fontFamilyName.Equals("BlinkMacSystemFont", StringComparison.OrdinalIgnoreCase);
    }

    private void ClbdestOverride_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ViewModel != null)
        {
        }
    }

    private async void BtnBrowseCustomSystemProxyPacPath_Click(object? sender, RoutedEventArgs e)
    {
        var fileName = await UI.OpenFileDialog(null);
        if (fileName.IsNullOrEmpty())
        {
            return;
        }

        txtCustomSystemProxyPacPath.Text = fileName;
    }

    private async void BtnBrowseCustomSystemProxyScriptPath_Click(object? sender, RoutedEventArgs e)
    {
        var fileName = await UI.OpenFileDialog(null);
        if (fileName.IsNullOrEmpty())
        {
            return;
        }

        txtCustomSystemProxyScriptPath.Text = fileName;
    }

    private void Window_Loaded(object? sender, RoutedEventArgs e)
    {
        // The local listening port was never bound in this window, so the
        // field always showed empty (and Save always failed validation).
        this.Bind(ViewModel, vm => vm.LocalPort, v => v.txtlocalPort.Text);
        btnCancel.Focus();
    }
}
