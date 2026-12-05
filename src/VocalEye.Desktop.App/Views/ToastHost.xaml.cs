using System.Windows.Controls;
using VocalEye.Desktop.App.Services;

namespace VocalEye.Desktop.App.Views;

public partial class ToastHost : UserControl
{
    public ToastHost()
    {
        ThemeService.EnsurePaletteLoaded();
        InitializeComponent();
    }
}
