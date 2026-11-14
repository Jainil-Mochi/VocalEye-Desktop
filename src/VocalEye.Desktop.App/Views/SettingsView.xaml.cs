using System.Windows.Controls;
using VocalEye.Desktop.App.Services;

namespace VocalEye.Desktop.App.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        ThemeService.EnsurePaletteLoaded();   // views need the palette brushes before they load
        InitializeComponent();
    }
}
