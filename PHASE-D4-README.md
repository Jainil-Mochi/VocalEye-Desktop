# VocalEye Desktop — design phase D4 (scroll and motion)

Copy `src/`, `tests/` and `docs/` over your repo. **Not compiled** (no .NET SDK where this was written); expect small
fixes on first build. D0–D3 must already be in place.

## What you get
* **Eased wheel scrolling** in the chat, the sidebar list and Settings (one notch ≈ 96 px with a smooth ease-out; keyboard and
  scroll-bar dragging still work and take over from the animation). Instant scrolling when Animations is Off or Windows'
  "Show animations" is off.
* **Virtualized messages:** the message list now builds only what is near the screen, so very long chats stay fast and light.
* **Follow the stream, but only if you are at the bottom.** Scroll up while a reply streams and the view stays where you are.
  A round **"jump to latest"** button fades in at the bottom right; when new content arrived it shows **"New reply"**.
  Clicking it glides to the bottom and re-attaches to the stream. Opening another chat starts at the bottom.
* **Header edge:** a hairline plus soft shadow under the chat header fades in when messages scroll beneath it.
* **Sidebar day groups** (Today, Yesterday, Previous 7 days, Older) with a **sticky label** for the group at the top once the
  list is scrolled. (The old "RECENT CHATS" caption is gone.)
* **Row entrance:** a chat that appears after the first load slides in from the left. Entrance flags (chat rows and messages)
  switch themselves off after about a second, so scrolling back or rebuilding the list never replays them.

## Files that REPLACE existing ones
`Views/ChatView.xaml`, `Views/ChatView.xaml.cs` (rewritten: scroll logic, grouping, sticky label), `Views/SettingsView.xaml`
(smooth scroll), `ViewModels/ChatViewModel.cs`, `ViewModels/ChatMessageViewModel.cs`,
`ViewModels/ConversationSummaryViewModel.cs`, `docs/design-system.md`.
New: `Behaviors/SmoothScroll.cs`, `Behaviors/SmoothScrollMath.cs`, `tests/.../ScrollAndMotionTests.cs`.

## Things to check on first run (these depend on WPF behaviour I can't run here)
1. **Long chat:** open or create a chat with many messages (paste a few long replies, or reopen an old one). Scrolling should stay smooth
   and memory flat. Jumping to the bottom of a very tall list may take a second pass to land exactly at the end — that is normal for variable-height items.
2. **Streaming:** send a message and, while it streams, scroll up a little. The view must stay put and the "New reply" pill must appear.
   Scroll back down (or click the pill): it re-attaches.
3. **Flicker check:** while a reply streams and you are at the bottom, the jump button must NOT flash. If it does, tell me — the
   scroll-change rule in `OnMessagesScrolled` needs a wider tolerance on your machine.
4. **Wheel:** one notch should feel like ~3 lines. Hold Ctrl (zoom) and it falls back to the normal behaviour.
5. **Sidebar:** with a few chats from different days you see the group headings; scroll the list and the sticky label updates.
6. **Animations → Off:** wheel scrolling is instant, the jump button just appears, no slide-ins.
7. Selecting text inside a long reply, then scrolling it out of view and back: the selection is lost (messages are rebuilt when they scroll back in).

## Known limits
* Deleting a chat has no exit animation (WPF lists don't animate removal without extra machinery); the row simply disappears.
* Settings cards don't "reveal on scroll" yet — that is part of the Settings redesign (D6).
* Sticky group label is a lightweight overlay (it follows the first visible conversation row), not a true pinned header.

## Next (D5): approvals and results
Action-sheet approval cards with tool icons and risk tint, collapsing "Approved" pills, result rows with file-type icons,
in-app dialogs and toasts instead of Windows message boxes.
