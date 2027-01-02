using System.Windows.Media;

namespace easyE.Views;

public partial class OptionSettingWindow
{
    private static Config _config;

    public OptionSettingWindow()
    {
        InitializeComponent();

        Loaded += OptionSettingWindow_Loaded;
        _config = ConfigTextHandler.Config;
        WindowsUtils.SetDarkBorder(this, ConfigTextHandler.Config.UiItem.CurrentTheme);
    }

    private void OptionSettingWindow_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        // The local listening port was never bound in this window, so the
        // field always showed empty (and Save always failed validation).
        this.Bind(ViewModel, vm => vm.LocalPort, v => v.txtlocalPort.Text);
    }

    private async Task InitSettingFont()
    {
        var lstFonts = await GetFonts(Utils.GetFontsPath());
        cmbcurrentFontFamily.ItemsSource = lstFonts.AppendEmpty();
    }

    private async Task<List<string>> GetFonts(string path)
    {
        var lstFonts = new List<string>();
        try
        {
            string[] searchPatterns = { "*.ttf", "*.ttc" };
            var files = new List<string>();
            foreach (var pattern in searchPatterns)
            {
                files.AddRange(Directory.GetFiles(path, pattern));
            }
            var culture = _config.UiItem.CurrentLanguage == Global.Languages.First() ? "zh-cn" : "en-us";
            var culture2 = "en-us";
            foreach (var ttf in files)
            {
                var families = Fonts.GetFontFamilies(Utils.GetFontsPath(ttf));
                foreach (var family in families)
                {
                    var typefaces = family.GetTypefaces();
                    foreach (var typeface in typefaces)
                    {
                        typeface.TryGetGlyphTypeface(out var glyph);
                        //var fontFace = glyph.Win32FaceNames[new CultureInfo("en-us")];
                        //if (!fontFace.Equals("Regular") && !fontFace.Equals("Normal"))
                        //{
                        //    continue;
                        //}
                        var fontFamily = glyph.Win32FamilyNames[new CultureInfo(culture)];
                        if (fontFamily.IsNullOrEmpty())
                        {
                            fontFamily = glyph.Win32FamilyNames[new CultureInfo(culture2)];
                            if (fontFamily.IsNullOrEmpty())
                            {
                                continue;
                            }
                        }
                        lstFonts.Add(fontFamily);
                        break;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Logging.SaveLog("GetFonts", ex);
        }

        var lst = lstFonts.OrderBy(t => t).ToList();
        return await Task.FromResult(lst);
    }

    private void ClbdestOverride_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (ViewModel != null)
        {
        }
    }

    private void BtnBrowseCustomSystemProxyPacPath_Click(object sender, RoutedEventArgs e)
    {
        if (UI.OpenFileDialog(out var fileName,
              "Txt|*.txt|All|*.*") != true)
        {
            return;
        }

        txtCustomSystemProxyPacPath.Text = fileName;
    }
}
