# VocalEye Desktop — design phase D2 (brand and opening screen)

Copy `src/`, `tests/` and `docs/` over your repo. **Not compiled** (no .NET SDK where this was written); expect small
fixes on first build. D0 + D1 must already be in place.

## What you get
* **Animated opening screen** (`Views/SplashView`): on start the orb grows and fades in, then the name, then the checklist.
  The orb breathes with a spinning ring while the backend starts, and plays one success ripple when everything is ready.
* **Real progress, three steps:** Starting the backend → Checking it is healthy → Loading your models and chats.
  Each step shows a pending circle, a spinning arc, a check that pops in, or a red cross.
* **Taking longer than usual:** after 8 seconds a hint appears with an Open settings button.
* **Failure state:** the orb dims and turns red, the failing step is marked, the reason is shown, and the buttons are
  Retry, Open settings and Copy details (puts the error on the clipboard).
* **Never a flash:** the screen stays at least 1.2 s, then holds 0.5 s for the success ripple, then fades and eases up to
  reveal the chat.
* **Comes back when needed:** if the backend doesn't return after Save and apply in Settings, the screen returns with the
  failure; Settings can be opened from it (Settings is layered above the opening screen). When it recovers, it hides again.
* Animations follow Settings → General → Animations (Expressive / Subtle / Off) and Windows' "Show animations".
* The old "Backend connection dashboard" is gone: the opening screen replaces it.

## Files that REPLACE existing ones
`Views/MainWindow.xaml` (the old dashboard layer is replaced by the opening screen), `ViewModels/MainViewModel.cs`
(drives the steps, retry, failure), `docs/design-system.md`. Everything else is new:
`Views/SplashView.xaml(.cs)`, `ViewModels/StartupViewModel.cs`, `StartupStepViewModel.cs`, `StartupPhase.cs`,
`StartupStepState.cs`, and `tests/.../StartupViewModelTests.cs`.

## How the steps map to what happens
1. **Starting the backend**: saved keys/settings are applied, then `BackendProcessManager.StartAsync` (which also waits for health).
2. **Checking it is healthy**: the connection health check and backend info.
3. **Loading your models and chats**: conversations, tools and models are loaded (`Chat.InitializeAsync`).
Note: step 1 includes the manager's own wait for `/health`, so step 2 is usually quick.

## Things to check on first run
1. Cold start: logo enters, steps tick, success ripple, fade into the chat. Takes about 2–3 s on a fast start.
2. Stop the backend path (set a wrong `ProjectPath` in appsettings): the screen stays, shows the red orb, the failed step and
   the reason; Retry works after you fix it; Copy details puts the text on the clipboard.
3. Slow start: add a delay or a big first-run to see the hint after 8 s.
4. Settings → General → Animations → Off: no entrance animation, the screen just disappears when ready.
5. Light theme: the screen and orb look right (the orb's glow is the same in both themes).

## Not in this patch
* Mica backdrop and the "logo flies into the title bar" shared-element effect (the orb in the title bar simply appears as the screen fades).
* A "View log" button (the app has no log viewer yet; Copy details is the substitute).
* Chat visuals and loaders: next phase (D3).
