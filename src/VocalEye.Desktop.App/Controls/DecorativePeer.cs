using System.Windows;
using System.Windows.Automation.Peers;

namespace VocalEye.Desktop.App.Controls;

/// <summary>
/// Hides a purely decorative control (logo, loader dots, shimmer) from screen readers, so they don't read out
/// "custom" or empty items. WPF has no AccessibilityView property, so this is done with an automation peer.
/// </summary>
internal sealed class DecorativePeer : FrameworkElementAutomationPeer
{
    public DecorativePeer(FrameworkElement owner) : base(owner) { }

    protected override bool IsControlElementCore() => false;
    protected override bool IsContentElementCore() => false;
    protected override string GetClassNameCore() => "Decoration";
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;
}
