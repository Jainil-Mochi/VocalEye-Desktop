# VocalEye Desktop — accessibility checklist (Phase 5)

Tick each item on a clean machine before closing the phase. "SR" = Windows Narrator (Win+Ctrl+Enter) or NVDA.

## Keyboard only (unplug the mouse)
- [ ] Tab reaches, in a sensible order: New chat, conversation list, model picker, message box, Send/Stop, Settings.
- [ ] Every focused control has a visible focus ring (buttons, list rows, text boxes, drop-downs).
- [ ] Ctrl+N new chat · Ctrl+L message box · Ctrl+M model drop-down · Ctrl+, settings · Esc stops a reply / leaves settings.
- [ ] In the conversation list: F2 renames, Delete deletes (with the confirmation), Enter opens.
- [ ] Enter sends, Shift+Enter adds a line. Approve and Deny are reachable with Tab and activate with Space/Enter.
- [ ] In Settings: sections can be chosen with the arrow keys; every field can be reached and changed; Esc returns to chat.
- [ ] Focus is never lost to nowhere after sending, approving, deleting a chat or closing Settings.

## Screen reader
- [ ] Icon-only buttons are announced by name (rename, delete, save title, cancel, dismiss error).
- [ ] Message box, model picker, API key and password boxes, folder box announce their purpose.
- [ ] "VocalEye replied." and "Approval needed: …" are announced when a turn ends.
- [ ] Errors are announced immediately (assertive); "N tool actions are waiting" is announced politely.
- [ ] Approval cards read: tool name, risk, what it will do, then the Approve / Deny buttons.
- [ ] Keys and passwords are never read out (the boxes are password boxes; the saved key is not shown).

## Visual
- [ ] Dark, Light and Match Windows themes: all text is readable, nothing is invisible or stuck on the old colours.
- [ ] Windows "text size" at 150%: nothing is cut off; the window can be resized.
- [ ] Information is never colour-only (risk badges have text; failed tools show ✕ and the word "Failed").
- [ ] Windows High Contrast: app stays usable. (Known gap: custom colours are not swapped for system colours yet.)

## Background behaviour
- [ ] Closing the window keeps VocalEye in the tray (first time shows a hint); Quit in the tray menu exits and stops the backend.
- [ ] Launching VocalEye a second time brings the running window forward instead of starting another backend.
- [ ] The global shortcut works from other apps; a taken shortcut shows a clear message in Settings → General.
- [ ] An approval request while the window is hidden or in the background raises a Windows notification; clicking it opens VocalEye.
- [ ] The window reopens where it was, also after unplugging a monitor (falls back to the default position).
