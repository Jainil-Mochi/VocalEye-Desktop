# VocalEye Desktop — Phase 5 (Desktop experience) patch

Copy `src/`, `tests/` and `docs/` over your repo. **Not compiled** (no .NET SDK where this was written); expect
small fixes on first build. Phases 2–4 must already be in place.

## 1. Project setup (App project)
In `VocalEye.Desktop.App.csproj` add (the tray icon uses WinForms' NotifyIcon; the `Using Remove` lines stop its
namespaces from clashing with WPF names like `Application` and `Button`):

```xml
<PropertyGroup>
  <UseWindowsForms>true</UseWindowsForms>
</PropertyGroup>
<ItemGroup>
  <Using Remove="System.Windows.Forms" />
  <Using Remove="System.Drawing" />
</ItemGroup>
```
If the project has no implicit usings, add `using System.IO;` / `System.Threading;` where the compiler asks.

## 2. Three small edits to files I haven't seen
**a) `MainWindow.xaml.cs`** — inject the shell and attach it FIRST (right after `InitializeComponent()`):

```csharp
public MainWindow(MainViewModel viewModel, IWindowShell shell)
{
    InitializeComponent();
    shell.Attach(this);          // must come before any code that subscribes to Closing
    DataContext = viewModel;
    // ...your existing code (Loaded → InitializeAsync, etc.)
}
```
Closing the window now hides it to the tray (when enabled). **If your code stops the backend inside a `Closing`
handler, move that to `Closed` (or `App.OnExit`)**, otherwise hiding to the tray would stop the backend.
`using VocalEye.Desktop.App.Services;` is needed.

**b) `App.xaml.cs`** — one running copy only. At the very top of `OnStartup` (before building the host):

```csharp
private SingleInstanceGuard? _instance;

protected override void OnStartup(StartupEventArgs e)
{
    _instance = SingleInstanceGuard.TryAcquire();
    if (_instance is null) { Shutdown(); return; }   // another copy was asked to come to the front
    // ...your existing startup (host, DI, creating and showing MainWindow)...
    _instance.StartListening(() => Dispatcher.Invoke(() =>
        Services.GetRequiredService<IWindowShell>().ShowMainWindow()));   // use your own way to reach the service provider
}

protected override void OnExit(ExitEventArgs e)
{
    _instance?.Dispose();
    base.OnExit(e);
}
```
Make sure `MainWindow` is resolved from DI so `IWindowShell` is injected.

**c) Nothing in `App.xaml` is required.** The theme dictionary is added at run time by `ThemeService`.

## 3. What was added
* **Tray icon and run in background:** icon drawn at run time; menu Open / New chat / Settings / Quit; left-click opens.
  Closing the window hides it (first time shows a hint). Quit really exits. Single instance via a named mutex.
* **Global shortcut:** default Ctrl+Alt+Space (changeable in Settings → General). Brings VocalEye to the front and
  focuses the message box. If another app owns the shortcut you are told in Settings.
* **Notifications:** a Windows notification when a reply needs approval and the window is hidden, minimised or not
  active; clicking it opens VocalEye. Can be turned off.
* **Window state:** position, size and maximised state are remembered; a position that is no longer on any screen
  is discarded (default position instead).
* **Themes:** Dark, Light, Match Windows (follows the Windows app-mode setting live). Palettes are in
  `Themes/Palette.Dark.xaml` and `Palette.Light.xaml`; all views now use `DynamicResource`. The title bar follows the theme.
  The connection dashboard keeps its light look.
* **Keyboard and screen readers:** Ctrl+N / Ctrl+L / Ctrl+M / Ctrl+, / Esc / F2 / Delete; names and accelerator keys on
  controls; live regions for errors, approvals and "VocalEye replied."; checklist in `docs/accessibility-checklist.md`.
* **Settings → General:** theme, tray behaviour, notifications, shortcut, shortcut list. These apply immediately and do
  not restart the backend.

## 4. Files that REPLACE existing ones
`ChatViewModel.cs`, `SettingsViewModel.cs`, `ChatView.xaml`, `SettingsView.xaml`, `SettingsTheme.xaml`, `ChatTheme.xaml`,
`ChatFeatureRegistration.cs`, `AppSettings.cs`. Everything else is new.

## 5. Known limits
* Notifications use the tray balloon (shown by Windows 10/11 as a toast); rich buttons inside toasts need a packaged app (Phase 7).
* "Start with Windows" is not included.
* Windows High Contrast colours are not mapped yet.
* While Focus Assist / Do Not Disturb is on, Windows may suppress the notification (the tray icon still works).
