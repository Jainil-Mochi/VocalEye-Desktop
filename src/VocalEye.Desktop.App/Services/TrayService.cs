using VocalEye.Desktop.Core.Interfaces;
using Forms = System.Windows.Forms;

namespace VocalEye.Desktop.App.Services;

/// <summary>
/// The notification-area icon, its menu, and Windows notifications (balloon/toast) for things that need the user
/// while the window is in the background. Uses WinForms NotifyIcon (WPF has none of its own).
/// </summary>
public sealed class TrayService : INotificationService, IDisposable
{
    private Forms.NotifyIcon? _icon;
    private System.Drawing.Icon? _iconImage;

    public bool NotificationsEnabled { get; set; } = true;

    public event EventHandler? OpenRequested;
    public event EventHandler? NewChatRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler? QuitRequested;

    public void Show()
    {
        if (_icon is not null) return;

        _iconImage = TrayIconFactory.Create();
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open VocalEye", null, (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add("New chat", null, (_, _) => NewChatRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add("Settings", null, (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quit VocalEye", null, (_, _) => QuitRequested?.Invoke(this, EventArgs.Empty));

        _icon = new Forms.NotifyIcon
        {
            Icon = _iconImage,
            Text = "VocalEye",
            ContextMenuStrip = menu,
            Visible = true
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) OpenRequested?.Invoke(this, EventArgs.Empty);
        };
        _icon.BalloonTipClicked += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
    }

    public void Notify(string title, string message)
    {
        if (!NotificationsEnabled || _icon is null) return;
        _icon.ShowBalloonTip(8000, title, message, Forms.ToolTipIcon.Info);
    }

    /// <summary>One-time hint shown the first time the window is hidden to the tray (so "where did it go?" has an answer).</summary>
    public void ShowTrayHint()
    {
        _icon?.ShowBalloonTip(5000, "VocalEye is still running",
            "It stays in the tray so your shortcut and approvals keep working. Right-click the icon to quit.", Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        if (_icon is not null)
        {
            _icon.Visible = false; // otherwise a ghost icon lingers until the mouse passes over it
            _icon.ContextMenuStrip?.Dispose();
            _icon.Dispose();
            _icon = null;
        }
        _iconImage?.Dispose();
        _iconImage = null;
    }
}
