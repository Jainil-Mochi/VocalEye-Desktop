using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Threading;
using VocalEye.Desktop.App.Services;

namespace VocalEye.Desktop.App.Controls;

/// <summary>
/// Read-only, selectable Markdown view. Bind <see cref="Markdown"/>; the FlowDocument is rebuilt when it changes
/// (the view model batches streamed text to ~50 ms, so rebuilds stay cheap). While <see cref="ShowCaret"/> is true a
/// blinking cursor follows the last character, like a reply being typed.
/// </summary>
public sealed class MarkdownViewer : RichTextBox
{
    private static readonly Brush CaretOn = Freeze(new SolidColorBrush(Color.FromRgb(0xA7, 0x8B, 0xFA)));

    private static Brush Freeze(Brush b) { b.Freeze(); return b; }

    private static DependencyProperty BrushProperty(string name, Color color) => DependencyProperty.Register(
        name, typeof(Brush), typeof(MarkdownViewer),
        new PropertyMetadata(Freeze(new SolidColorBrush(color)), (d, _) => ((MarkdownViewer)d).Rebuild()));

    public static readonly DependencyProperty MarkdownProperty = DependencyProperty.Register(
        nameof(Markdown), typeof(string), typeof(MarkdownViewer),
        new PropertyMetadata(string.Empty, (d, _) => ((MarkdownViewer)d).Rebuild()));

    public static readonly DependencyProperty ShowCaretProperty = DependencyProperty.Register(
        nameof(ShowCaret), typeof(bool), typeof(MarkdownViewer),
        new PropertyMetadata(false, (d, _) => ((MarkdownViewer)d).Rebuild()));

    public static readonly DependencyProperty CodeBackgroundProperty = BrushProperty(nameof(CodeBackground), Color.FromRgb(0x0B, 0x10, 0x20));
    public static readonly DependencyProperty CodeForegroundProperty = BrushProperty(nameof(CodeForeground), Color.FromRgb(0xC4, 0xB5, 0xFD));
    public static readonly DependencyProperty LinkForegroundProperty = BrushProperty(nameof(LinkForeground), Color.FromRgb(0x60, 0xA5, 0xFA));
    public static readonly DependencyProperty CodeHeaderBackgroundProperty = BrushProperty(nameof(CodeHeaderBackground), Color.FromRgb(0x1E, 0x28, 0x50));
    public static readonly DependencyProperty BlockBorderProperty = BrushProperty(nameof(BlockBorder), Color.FromRgb(0x26, 0x30, 0x5A));
    public static readonly DependencyProperty MutedForegroundProperty = BrushProperty(nameof(MutedForeground), Color.FromRgb(0x93, 0xA0, 0xCF));

    public string? Markdown { get => (string?)GetValue(MarkdownProperty); set => SetValue(MarkdownProperty, value); }
    public bool ShowCaret { get => (bool)GetValue(ShowCaretProperty); set => SetValue(ShowCaretProperty, value); }
    public Brush CodeBackground { get => (Brush)GetValue(CodeBackgroundProperty); set => SetValue(CodeBackgroundProperty, value); }
    public Brush CodeForeground { get => (Brush)GetValue(CodeForegroundProperty); set => SetValue(CodeForegroundProperty, value); }
    public Brush LinkForeground { get => (Brush)GetValue(LinkForegroundProperty); set => SetValue(LinkForegroundProperty, value); }
    public Brush CodeHeaderBackground { get => (Brush)GetValue(CodeHeaderBackgroundProperty); set => SetValue(CodeHeaderBackgroundProperty, value); }
    public Brush BlockBorder { get => (Brush)GetValue(BlockBorderProperty); set => SetValue(BlockBorderProperty, value); }
    public Brush MutedForeground { get => (Brush)GetValue(MutedForegroundProperty); set => SetValue(MutedForegroundProperty, value); }

    private Run? _caretRun;
    private DispatcherTimer? _blink;
    private bool _caretVisible = true;

    public MarkdownViewer()
    {
        IsReadOnly = true;
        IsDocumentEnabled = true; // lets hyperlinks and the code-block buttons be clicked inside the RichTextBox
        BorderThickness = new Thickness(0);
        Background = Brushes.Transparent;
        Padding = new Thickness(0);
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        Focusable = true;

        AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler(OnRequestNavigate));
        PreviewMouseWheel += ForwardMouseWheel;
        Loaded += (_, _) => { MotionSettings.Changed += OnMotionChanged; UpdateBlink(); };
        Unloaded += (_, _) => { MotionSettings.Changed -= OnMotionChanged; StopBlink(); };
        IsVisibleChanged += (_, _) => UpdateBlink();
    }

    private void Rebuild()
    {
        var theme = new MarkdownTheme(Foreground, CodeBackground, CodeForeground, LinkForeground,
            new SolidColorBrush(Color.FromRgb(0x7C, 0x3A, 0xED)), CodeHeaderBackground, BlockBorder, MutedForeground, CaretOn);

        Document = MarkdownFlowDocumentBuilder.Build(Markdown, theme, ShowCaret, out _caretRun);
        _caretVisible = true;
        UpdateBlink();
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == ForegroundProperty) Rebuild();
    }

    // ───────────────────────── Blinking caret ─────────────────────────

    private void OnMotionChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(UpdateBlink);

    private void UpdateBlink()
    {
        if (ShowCaret && IsLoaded && IsVisible && MotionSettings.AnimationsEnabled)
        {
            _blink ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(530) };
            _blink.Tick -= OnBlink;
            _blink.Tick += OnBlink;
            if (!_blink.IsEnabled) _blink.Start();
        }
        else
        {
            StopBlink(); // no motion: the caret simply stays visible
            if (_caretRun is not null) _caretRun.Foreground = CaretOn;
        }
    }

    private void StopBlink() => _blink?.Stop();

    private void OnBlink(object? sender, EventArgs e)
    {
        if (_caretRun is null) return;
        _caretVisible = !_caretVisible;
        _caretRun.Foreground = _caretVisible ? CaretOn : Brushes.Transparent;
    }

    // ───────────────────────── Links and wheel ─────────────────────────

    private static void OnRequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        // Policy: only explicit user clicks on http/https/mailto links are opened, in the default browser.
        if (!MarkdownFlowDocumentBuilder.TryGetSafeUri(e.Uri?.OriginalString, out var uri)) return;
        try { Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }); }
        catch { /* no default handler; ignore */ }
    }

    // The RichTextBox would swallow the wheel; pass it to the parent so the chat list scrolls.
    private void ForwardMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled) return;
        e.Handled = true;
        var args = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = this };
        (VisualTreeHelper.GetParent(this) as UIElement)?.RaiseEvent(args);
    }
}
