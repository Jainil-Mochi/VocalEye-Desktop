# VocalEye Desktop — design phase D3 (chat visuals)

Copy `src/`, `tests/` and `docs/` over your repo. **Not compiled** (no .NET SDK where this was written); expect small
fixes on first build. D0 + D1 + D2 must already be in place.

## What changes in the chat
* **Open assistant messages:** no box around replies. A small orb avatar, the name "VocalEye", the model, then the text.
  Your messages stay as gradient bubbles on the right (rounder, up to 640 px wide).
* **Before the first word:** three bouncing dots and "Thinking".
* **While text streams:** a blinking caret at the end of the text (it solidifies if animations are off).
* **Send ↔ Stop:** one round button; the arrow shrinks away and a stop square grows in while a reply is on its way
  (Enter sends, Esc or the button stops). The message box gets a soft pulsing accent outline while a reply is coming.
* **Model chip** moved into the message box (bottom left), with the warning text beside it.
* **Markdown:** better spacing and line height; **tables** (pipe tables); **code blocks** with a header showing the language
  (C#, JavaScript, …) and a **Copy** button that shows a check for 1.5 s; selectable code with horizontal scroll.
* **Hover actions:** hover or focus a finished reply to get a Copy button (shows a check after copying).
* **Entrance:** live messages slide up and fade in; messages loaded from history appear without animation.
* **Placeholders:** grey shimmering rows in the sidebar while the conversation list loads, and in the message area while a
  conversation's history loads. The empty chat now shows the orb and "How can I help?".
* **Screen readers:** each row is announced as "You: …" or "VocalEye: …".
* The **design lab** has a new "Chat messages" section (bubble, Markdown sample with code and table, streaming caret).

## Files that REPLACE existing ones
`ChatFeatureRegistration.cs`, `Views/ChatView.xaml`, `Views/DesignLabWindow.xaml`, `ViewModels/ChatViewModel.cs`, `ViewModels/ChatMessageViewModel.cs`,
`Controls/MarkdownFlowDocumentBuilder.cs`, `Controls/MarkdownViewer.cs`, `Controls/OrbLogo.xaml.cs`,
`docs/design-system.md`. New: `Controls/CodeFence.cs`, `Services/WpfClipboardService.cs`,
`Core/Interfaces/IClipboardService.cs`, `tests/.../ChatVisualsTests.cs`.

## Registration
`ChatFeatureRegistration.cs` (included, replaces yours) now registers `IClipboardService` for the Copy button on replies.

## Notes
* Pipe tables need no new package (Markdig's built-in extension).
* Code is not syntax-coloured yet; a highlighter can be added later without changing the layout.
* "Regenerate" is not included: the backend history is append-only, so resending would duplicate your message.

## Things to check on first run
1. Send a message: dots, then text with a blinking caret, then the caret disappears; Send turns into Stop and back.
2. Ask for code ("show a C# hello world") and a table: header with language and Copy; table borders look right in both themes.
3. Hover a reply: Copy appears; click it: check mark, text is on the clipboard.
4. Reopen an old chat: shimmer rows briefly, then messages without animation.
5. Settings → General → Animations → Off: no bounce, no caret blink, no slide; everything still works.
6. Narrator / NVDA: rows read as "You: …" / "VocalEye: …".

## Next (D4): scroll and motion
Eased wheel scrolling, a virtualized message list (needed for 1,000-message chats), scroll-to-bottom button with "New reply" badge,
header shadow on scroll, sticky day groups in the sidebar, list item animations.
