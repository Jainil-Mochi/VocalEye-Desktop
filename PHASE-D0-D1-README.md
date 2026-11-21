# VocalEye Desktop — design phases D0 + D1 (foundations and window shell)

Copy `src/`, `tests/` and `docs/` over your repo. **Not compiled** (no .NET SDK where this was written); expect
small fixes on first build. Phases 2–5 (with the theme fixes) must already be in place.

## What you get
**D0 — design foundations**
* `Themes/Tokens.xaml`: fonts, type scale, spacing, radii, motion timings, icon glyphs, brand accent.
* `Themes/Controls.xaml`: thin scroll bars, tooltips, context menus, Primary / Secondary / Danger / Icon buttons, toggle switch, chip.
  Loaded app-wide at startup (and by the views that use them).
* **Orb logo** (`Controls/OrbLogo`): the glowing orb that breathes. States: Idle, Working (faster + spinning ring),
  Error (dim, red tint), Success (one ripple). Pauses when hidden.
* `TypingDots` and `ShimmerBlock` loader primitives (wired into the chat in D3).
* Animations setting (Settings → General): Expressive / Subtle / Off. Windows' "Show animations" setting always wins.
* **Design lab** (Settings → General → Open the design lab): every colour, type size, control, orb state and loader.
* `docs/design-system.md`.

**D1 — window shell**
* Custom title bar: sidebar toggle, orb + name (the orb reflects the connection: breathing = connected,
  spinning = connecting, red = offline), connection pill, minimise / maximise / close. Drag to move, double-click to maximise.
* Sidebar collapses to a 72 px icon rail (Ctrl+B or the title-bar button), animated; the choice is remembered.
* Sidebar uses real icons instead of emoji; backend status moved from the sidebar to the title bar.
* The "not connected" screen now shows the orb (spinning while connecting) with Check connection / Settings.

## Files that REPLACE existing ones
`Views/MainWindow.xaml` (full replacement: custom chrome, title bar, layers), `Views/ChatView.xaml`, `Views/SettingsView.xaml`,
`Themes/SettingsTheme.xaml`, `ViewModels/ChatViewModel.cs`, `ViewModels/PreferencesViewModel.cs`,
`Services/ThemeService.cs`, `ChatFeatureRegistration.cs`, `Core/Settings/AppSettings.cs`. Everything else is new.
`MainWindow.xaml.cs` needs no change (keep `shell.Attach(this)` if you added it).

## Fonts (optional but recommended)
The app works with Segoe UI Variable out of the box. For the intended look, download two free (SIL OFL) fonts and
put the files here:
```
src/VocalEye.Desktop.App/Resources/Fonts/Inter-Regular.ttf, Inter-Medium.ttf, Inter-SemiBold.ttf, Inter-Bold.ttf
src/VocalEye.Desktop.App/Resources/Fonts/JetBrainsMono-Regular.ttf, JetBrainsMono-Bold.ttf
```
Then in `VocalEye.Desktop.App.csproj`:
```xml
<ItemGroup>
  <Resource Include="Resources\Fonts\*.ttf" />
</ItemGroup>
```
Nothing else changes: `FontUi` and `FontMono` already point there and fall back to Windows fonts when the files are missing.

## Things to check on first run
1. Title bar looks right and the window can be dragged, resized, minimised, maximised and closed (close still honours
   "keep running in the tray").
2. Maximised, nothing is cut off at the screen edges. If a few pixels are, adjust the padding in
   `Behaviors/MaximizeInsetBehavior.cs` (it uses `SystemParameters.WindowResizeBorderThickness`).
3. Ctrl+B collapses and restores the sidebar; icons show correctly (Segoe Fluent Icons needs Windows 11; Windows 10
   falls back to Segoe MDL2 Assets, which has the same icons used here).
4. Settings → General → Animations: Off stops the orb, dots and shimmer; Subtle shortens them.
5. Design lab opens from Settings → General and looks right in Dark, Light and Match Windows.

## Known limits (next phases)
* The full animated opening screen, progress steps and timeout handling arrive in D2; this patch only restyles the
  "not connected" screen with the orb.
* Chat message styling, loaders in the conversation, scroll animations, approvals restyle: D3–D5.
* Snap-layout flyout on the maximise button and Mica backdrop are not included.
