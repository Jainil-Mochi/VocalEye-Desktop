using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using VocalEye.Desktop.App.Behaviors;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.App.ViewModels;

namespace VocalEye.Desktop.App.Views;

public partial class ChatView : UserControl
{
    // State the XAML binds to (scroll edge, "jump to latest" button, sticky day label).
    public static readonly DependencyProperty IsScrolledProperty = DependencyProperty.Register(
        nameof(IsScrolled), typeof(bool), typeof(ChatView), new PropertyMetadata(false));
    public static readonly DependencyProperty IsAwayFromBottomProperty = DependencyProperty.Register(
        nameof(IsAwayFromBottom), typeof(bool), typeof(ChatView), new PropertyMetadata(false));
    public static readonly DependencyProperty HasUnseenContentProperty = DependencyProperty.Register(
        nameof(HasUnseenContent), typeof(bool), typeof(ChatView), new PropertyMetadata(false));
    public static readonly DependencyProperty StickyGroupNameProperty = DependencyProperty.Register(
        nameof(StickyGroupName), typeof(string), typeof(ChatView), new PropertyMetadata(string.Empty));

    public bool IsScrolled { get => (bool)GetValue(IsScrolledProperty); set => SetValue(IsScrolledProperty, value); }
    public bool IsAwayFromBottom { get => (bool)GetValue(IsAwayFromBottomProperty); set => SetValue(IsAwayFromBottomProperty, value); }
    public bool HasUnseenContent { get => (bool)GetValue(HasUnseenContentProperty); set => SetValue(HasUnseenContentProperty, value); }
    public string StickyGroupName { get => (string)GetValue(StickyGroupNameProperty); set => SetValue(StickyGroupNameProperty, value); }

    private ChatViewModel? _vm;
    private ScrollViewer? _messageScroller;
    private ScrollViewer? _listScroller;

    /// <summary>True while the user is at (or near) the bottom: new text then keeps following the end.</summary>
    private bool _pinned = true;

    public ChatView()
    {
        ThemeService.EnsurePaletteLoaded();   // views need the palette brushes before they load
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Composer.Focus();

        // The message list and the sidebar list own their ScrollViewers (they are inside the controls' templates).
        MessageList.ApplyTemplate();
        _messageScroller ??= MessageList.Template.FindName("MessageScroller", MessageList) as ScrollViewer;
        if (_messageScroller is not null)
        {
            _messageScroller.ScrollChanged -= OnMessagesScrolled;
            _messageScroller.ScrollChanged += OnMessagesScrolled;
        }

        ConversationList.ApplyTemplate();
        _listScroller ??= FindDescendant<ScrollViewer>(ConversationList);
        if (_listScroller is not null)
        {
            _listScroller.ScrollChanged -= OnListScrolled;
            _listScroller.ScrollChanged += OnListScrolled;
        }
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_vm is not null)
        {
            _vm.FocusComposerRequested -= OnFocusComposer;
            _vm.FocusModelPickerRequested -= OnFocusModelPicker;
            _vm.ScrollToEndRequested -= OnScrollToEnd;
            _vm.Messages.CollectionChanged -= OnMessagesChanged;
        }
        _vm = e.NewValue as ChatViewModel;
        if (_vm is not null)
        {
            _vm.FocusComposerRequested += OnFocusComposer;
            _vm.FocusModelPickerRequested += OnFocusModelPicker;
            _vm.ScrollToEndRequested += OnScrollToEnd;
            _vm.Messages.CollectionChanged += OnMessagesChanged;
            GroupConversationsByDay(_vm);
        }
    }

    // ───────────────────────── Sidebar: day groups ─────────────────────────

    /// <summary>Newest first, grouped as Today / Yesterday / Previous 7 days / Older.</summary>
    private static void GroupConversationsByDay(ChatViewModel vm)
    {
        var view = CollectionViewSource.GetDefaultView(vm.Conversations);
        view.GroupDescriptions.Clear();
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ConversationSummaryViewModel.GroupName)));
        view.SortDescriptions.Clear();
        view.SortDescriptions.Add(new SortDescription(nameof(ConversationSummaryViewModel.UpdatedAt), ListSortDirection.Descending));
    }

    /// <summary>Once the list is scrolled, show which day group is at its top (a "sticky" header).</summary>
    private void OnListScrolled(object sender, ScrollChangedEventArgs e) => UpdateStickyGroup();

    private void UpdateStickyGroup()
    {
        if (_listScroller is null || _listScroller.VerticalOffset <= 4)
        {
            StickyGroupName = string.Empty;
            return;
        }

        // The first conversation row under the top edge tells us the group (headers themselves are not rows).
        foreach (var y in new[] { 4.0, 30.0, 56.0 })
        {
            if (ConversationList.InputHitTest(new Point(40, y)) is DependencyObject hit
                && FindAncestor<ListBoxItem>(hit) is { DataContext: ConversationSummaryViewModel conversation })
            {
                StickyGroupName = conversation.GroupName;
                return;
            }
        }
    }

    // ───────────────────────── Messages: follow the stream, jump to latest ─────────────────────────

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // A different conversation (or a new chat) starts at the bottom again.
        if (e.Action != NotifyCollectionChangedAction.Reset) return;
        _pinned = true;
        HasUnseenContent = false;
        IsAwayFromBottom = false;
    }

    private void OnScrollToEnd(object? sender, EventArgs e)
    {
        if (_messageScroller is null) return;

        if (_pinned)
            Dispatcher.BeginInvoke(() => _messageScroller.ScrollToEnd(), System.Windows.Threading.DispatcherPriority.Background);
        else
            HasUnseenContent = true; // something new arrived while the user is reading further up
    }

    private void OnMessagesScrolled(object sender, ScrollChangedEventArgs e)
    {
        if (_messageScroller is null) return;

        IsScrolled = _messageScroller.VerticalOffset > 6;

        // Growing content alone (a reply streaming in) must not unpin the view; only an actual scroll decides.
        if (e.VerticalChange != 0 || e.ExtentHeightChange == 0)
            _pinned = _messageScroller.ScrollableHeight - _messageScroller.VerticalOffset <= 48;

        IsAwayFromBottom = !_pinned && _messageScroller.ScrollableHeight > 0;
        if (_pinned) HasUnseenContent = false;
    }

    private void OnJumpToLatest(object sender, RoutedEventArgs e)
    {
        if (_messageScroller is null) return;
        _pinned = true;
        HasUnseenContent = false;
        IsAwayFromBottom = false;
        SmoothScroll.AnimateToEnd(_messageScroller);
    }

    // ───────────────────────── Focus requests ─────────────────────────

    private void OnFocusComposer(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() => { Composer.Focus(); Keyboard.Focus(Composer); }, System.Windows.Threading.DispatcherPriority.Input);

    private void OnFocusModelPicker(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() => { ModelPicker.Focus(); ModelPicker.IsDropDownOpen = true; },
            System.Windows.Threading.DispatcherPriority.Input);

    // Enter sends, Shift+Enter inserts a new line.
    private void Composer_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) return;
        if (_vm?.SendMessageCommand.CanExecute(null) == true)
            _vm.SendMessageCommand.Execute(null);
        e.Handled = true;
    }

    // ───────────────────────── Inline rename editor ─────────────────────────

    private void RenameBox_Loaded(object sender, RoutedEventArgs e) { }

    private void RenameBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is TextBox box && box.IsVisible)
            box.Dispatcher.BeginInvoke(() => { box.Focus(); box.SelectAll(); }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void RenameBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not TextBox { DataContext: ConversationSummaryViewModel conversation } || _vm is null) return;
        if (e.Key == Key.Enter) { _vm.RenameConversationCommand.Execute(conversation); e.Handled = true; }
        else if (e.Key == Key.Escape) { _vm.CancelRenameCommand.Execute(conversation); e.Handled = true; }
    }

    // ───────────────────────── Helpers ─────────────────────────

    private static T? FindDescendant<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) return match;
            if (FindDescendant<T>(child) is { } deeper) return deeper;
        }
        return null;
    }

    private static T? FindAncestor<T>(DependencyObject? start) where T : DependencyObject
    {
        for (var d = start; d is not null; d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            if (d is T match) return match;
        return null;
    }
}
