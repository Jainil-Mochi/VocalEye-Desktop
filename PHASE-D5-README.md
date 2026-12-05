# VocalEye Desktop — design phase D5 (approvals, results, dialogs and toasts)

Copy `src/`, `tests/` and `docs/` over your repo. **Not compiled** (no .NET SDK where this was written); expect small
fixes on first build. D0–D4 must already be in place.

## What changes
* **Approval cards** are redesigned (see `docs/design-system.md`): tool icon tile tinted by risk, headline, fields, previews,
  a main button in the tool's own words, and a compact **Approved / Denied pill** with a check animation once decided.
  The Approve / Deny buttons have descriptive screen-reader names ("Send email: Send an email").
* **Tool results:** a status tile, the tool name and, for files, folders and links, a row with a **file-type icon** (PDF, Word,
  text, code, image, sheet, slides, folder, link), the name, the type label and **Open** / **Show in folder**.
* **In-app confirmation dialog** replaces the Windows message box. Deleting a chat now shows a red **Delete** button and starts
  focused on Cancel. One dialog at a time (others queue), Esc cancels, the app behind is disabled while it is open.
* **Toasts** (bottom right, max three, self-dismissing): a busy clipboard, an artifact that can't be opened, "Stopped…" after you stop an
  approval turn, and the result of **Save and apply** in Settings. If toasts aren't available the old banner is used, so nothing is lost.
* Settings → General → Design lab card has **Preview toasts** and **Preview dialog** buttons to check the look in any theme.

## Files that REPLACE existing ones
`Views/ChatView.xaml`, `Views/MainWindow.xaml`, `Views/SettingsView.xaml`, `ChatFeatureRegistration.cs`,
`ViewModels/ChatViewModel.cs`, `MainViewModel.cs`, `PreferencesViewModel.cs`, `SettingsViewModel.cs`, `ApprovalCardViewModel.cs`,
`ToolResultViewModel.cs`, `ArtifactViewModel.cs`, `Core/Approvals/ToolDisplay.cs`, `docs/design-system.md`.
New: `Services/DialogRequest.cs`, `IRichDialogService.cs`, `DialogViewModel.cs`, `DialogCenter.cs`, `ToastViewModel.cs`, `ToastCenter.cs`,
`Views/ToastHost.xaml(.cs)`, `Views/DialogOverlay.xaml(.cs)`, `Core/Artifacts/FileCategory.cs`, `FileTypeInfo.cs`,
`Core/Interfaces/IToastService.cs`, `ToastKind.cs`, `tests/.../ApprovalsAndFeedbackTests.cs`.

## Notes
* `MainViewModel` gets two more constructor parameters (`DialogCenter`, `ToastCenter`); dependency injection supplies them.
  If any of your own tests construct `MainViewModel`, add those two arguments.
* `WpfDialogService` (Windows message box) is no longer registered. You can delete the file if you like; nothing else uses it.
* Toast entrance animation and the dialog pop respect Animations only partly: the dialog pop does; the toast slide-in is a short
  fixed animation. (D7 polish.)

## Things to check on first run
1. Ask for a file ("make a PDF about AI basics"): the card shows the document icon tile, "Create file" and "Deny"; approve it and
   the card collapses to "Approved · Create a file" with a pop; the result row shows a PDF tile with Open and Show in folder.
2. Ask for an email: the tile is red-tinted and the button says "Send email". Deny it: the pill shows a grey cross.
3. Delete a chat: dimmed overlay, red Delete, focus on Cancel; Esc cancels; Tab can't reach the app behind.
4. Settings → General → Preview toasts / Preview dialog in Dark and Light.
5. Screen reader: toasts are announced; approval buttons read with the tool name.

## Next (D6): sidebar search, Settings redesign, first-run setup, empty states
Search in the sidebar, a redesigned Settings, a 3-step first-run setup (add key → test → start), empty states with suggestion chips.
