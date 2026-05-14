using System.Diagnostics;
using System.Windows.Navigation;

namespace STranslate.Plugin.Translate.FreeDict.View;

public partial class SettingsView
{
    public SettingsView() => InitializeComponent();

    private void Hyperlink_OnRequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }
}
