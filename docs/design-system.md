# VocalEye Desktop — design system (D0)

Colours change with the theme and live in `Themes/Palette.Dark.xaml` / `Palette.Light.xaml` (same keys in both).
Everything else lives in `Themes/Tokens.xaml`. Use these instead of one-off numbers.

| Need | Use |
|---|---|
| Text, surfaces, borders | `{DynamicResource TextPrimaryBrush}`, `SurfaceBrush`, `BorderBrushSubtle` … (always **Dynamic**, never Static) |
| Brand accent | `{StaticResource AccentBrush}` (violet → blue, same in both themes) |
| Fonts | `FontUi` (Inter), `FontMono` (JetBrains Mono), `FontIcons` (Segoe Fluent Icons) |
| Sizes | `FontSizeCaption 12 · Body 14 · Lead 16 · Title 20 · Display 28` |
| Spacing | `SpaceXs 4 · Sm 8 · Md 12 · Lg 16 · Xl 24 · Xxl 32` |
| Corners | `CornerSm 6 · Md 10 · Lg 14 · Xl 20 · Pill` |
| Motion | `DurFast .12 s · Base .2 · Slow .32 · Slower .5`, easing `EaseOut`, `EaseInOut` |
| Icons | `Text="{StaticResource GlyphSettings}"` with `FontFamily="{StaticResource FontIcons}"` (no emoji) |

Controls (in `Themes/Controls.xaml`): `PrimaryButton`, `SecondaryButton`, `DangerButton`, `IconButton`,
`ToggleSwitch`, `Chip`; scroll bars, tooltips, context menus are restyled app-wide.
Custom controls (`Controls/`): `OrbLogo` (states Idle / Working / Error / Success), `TypingDots`, `ShimmerBlock`.

Rules
* Animate only opacity and transforms. Stop animations when a control is hidden. Respect `MotionSettings`.
* Every icon-only button needs `AutomationProperties.Name` and a tooltip.
* Anything new gets a row in the design lab (Settings → General → Open the design lab).

## Opening screen (D2)
`Views/SplashView` is driven by `StartupViewModel` (real progress, not a fake bar): three steps — starting the backend,
checking it is healthy, loading models and chats. It has a "taking longer than usual" hint after 8 s, a failure state with
Retry / Open settings / Copy details, a minimum display time (so it never flashes) and a hand-off fade into the app.
The orb shows the phase: working (spinning ring), success (one ripple), error (dim, red).

## Chat visuals (D3)
* **Messages:** your messages are gradient bubbles on the right; VocalEye's replies sit on the page with a small orb avatar
  (it only animates while that reply is being written), the name and the model, and hover actions (Copy).
* **Loaders:** three bouncing dots + "Thinking" before the first word; a blinking caret while text streams; the Send button
  morphs into Stop; the message box gets a pulsing accent outline; grey shimmer rows while chats or history load.
* **Markdown:** headings, lists, quotes, links, tables, inline code and code blocks with a header (language + Copy).
* **Motion:** live messages slide up 14 px and fade in (history messages just appear). All of it follows the Animations setting.

## Scroll and motion (D4)
* **Eased wheel scrolling** (`Behaviors/SmoothScroll`, `SmoothScrollMath`): one wheel notch moves 96 px with an exponential ease-out
  (frame-rate independent). Used on the messages, the sidebar list and Settings. Off when animations are off.
* **Virtualized message list:** only the messages near the viewport are built (pixel scrolling), so a 1,000-message chat stays light.
* **Follow, don't fight:** new text keeps following the bottom only while you are at the bottom. Scroll up and it stops; a
  **"New reply"** pill (with a down arrow) appears bottom right, and jumps back with an eased glide.
* **Header edge:** a hairline and soft shadow fade in under the chat header once messages scroll beneath it.
* **Sidebar:** chats are grouped Today / Yesterday / Previous 7 days / Older, with a sticky label for the group at the top of a scrolled list.
  A chat that appears after the first load slides in; entrance flags switch themselves off so rebuilt rows never replay them.

## Approvals, results, dialogs and toasts (D5)
* **Approval cards:** a tinted icon tile for the tool (amber = changes, red = sends/irreversible, blue = read only), the plain-language
  headline, fields, collapsible previews, raw arguments, and a main button in the tool's own words ("Create file", "Send email").
  Once decided the card collapses to a compact pill ("Approved · Send an email" with a check that pops in, or a grey cross for Denied).
* **Results:** a status tile (check / cross), the tool name, and file rows with a type icon (PDF, Word, text, code, image, sheet,
  slides, folder, link — each with its own tint) plus Open and Show in folder.
* **In-app dialogs** (`DialogCenter`, `IRichDialogService`): a dimmed overlay with a card; one at a time, queued; everything
  behind is disabled; Esc cancels; destructive ones have a red confirm button and start on Cancel.
* **Toasts** (`ToastCenter`, `IToastService`): up to three short messages bottom right, self-dismissing (errors stay longer), each
  announced politely to screen readers. Used for things worth a glance that are not failures (a busy clipboard, a file that moved,
  "Saved. 3 models available."). Real errors still use the red banner.
