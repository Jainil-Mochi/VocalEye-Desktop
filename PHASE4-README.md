# VocalEye Desktop — Phase 4 (Models and settings) patch

Copy `src/` and `tests/` over your repo. **Not compiled** (no .NET SDK where this was written);
expect small fixes on first build. Phases 2 and 3 (with the B6 update) must already be in place.

## 1. Project setup
* `Directory.Packages.props`: add `System.Security.Cryptography.ProtectedData` (DPAPI) and reference it from
  `VocalEye.Desktop.Infrastructure` (`<PackageReference Include="System.Security.Cryptography.ProtectedData" />`).
* `VocalEye.Desktop.Infrastructure.csproj`: reference Core. If it targets plain `net10.0`, that is fine
  (ProtectedData is Windows-only at run time; the app is Windows-only anyway).
* `VocalEye.Desktop.App.csproj`: reference Infrastructure (and Hosting, already there).
* `VocalEye.Desktop.UnitTests.csproj`: reference Infrastructure too (storage tests).
* If implicit usings are off in a project, add `using System.IO;` / `System.Linq;` where the compiler asks.

## 2. Files that REPLACE existing ones
`ChatService.cs`, `ChatFeatureRegistration.cs`, `Converters/Converters.cs`, `ChatViewModel.cs`,
`ChatView.xaml`, `ChatView.xaml.cs`, **`MainViewModel.cs`**, **`Views/MainWindow.xaml`**, `ChatServiceApprovalTests.cs`.
`MainViewModel` and `MainWindow.xaml` are complete replacements of your Phase 1 versions (they keep the dashboard,
the connection logic and the chat; they add Settings). Everything else is new.

## 3. Nothing else to wire
`AddChatFeature(...)` now also registers settings, the DPAPI secret store, the email tester, the folder probe,
the backend environment applier and restarter, and `SettingsViewModel`. `MainViewModel` gets its new
constructor parameters from DI.

## 4. How settings reach the backend
Saved keys and settings are set as environment variables of the desktop process right before every backend
start (`MainViewModel.ConnectAsync` and the restart after Save); the backend child inherits them
(`Llm__Providers__groq__ApiKey`, `Llm__Default__Provider/Model`, `Tools__Output__OutputDirectory`,
`Tools__Email__*`, `Tools__Desktop__*`). Nothing secret is written to a JSON file; secrets live in
`%AppData%\VocalEye\Desktop\secrets.bin`, encrypted with DPAPI (current Windows user). Non-secret settings are in
`settings.json` in the same folder.
* `BackendProcessManager` must **inherit the parent environment** (the .NET default; do not clear
  `ProcessStartInfo.Environment`) and must **not log environment values**.
* `BackendRestarter` uses `StopAsync()` then `StartAsync(ct)` on `BackendProcessManager`. It assumes the base URL,
  port and access token stay the same across a restart. If your manager picks a new port or token per start,
  the HTTP client and `AuthenticationHandler` need to read them from the manager instead.

## 5. What the screens do
* **Model picker** above the composer: lists GET /api/models, defaults to the backend default, is remembered per
  conversation (also restored from the chat's backend model), is sent as `model` with each message and with
  approval decisions, and warns for models without tools and for Gemini 3 (known tool-call limit).
  After a 502/504 or stream error the banner offers **Retry** and **Switch model**.
* **First run:** an empty model list shows "Set up a model" and opens Settings automatically once.
* **Settings → Models:** key per provider (masked, never shown again, remove/replace), Ollama address, default model,
  **Test** per provider (sends one tiny message with that provider's model, then deletes the test chat).
* **Email:** SMTP host/port/STARTTLS/user/password/from/allowed domains and **Send test email to myself**
  (STARTTLS on 587 or none; port 465 implicit TLS is not supported by .NET's SmtpClient).
* **Tools:** list with risk badges and "asks first", a switch to turn desktop commands off, and extra allowed apps.
* **Folders:** output folder with Browse, Use default, and a write **Test**.
* **Save and apply** writes everything, restarts the backend, and refreshes the model list. Open Settings is
  disabled while a reply is streaming.

## 6. Limits to know
* Built-in allowed apps cannot be removed: .NET configuration cannot delete default entries through environment
  variables. Use the "open apps and pages" switch to block them all.
* Azure OpenAI is not offered yet (it needs endpoint and model settings the shipped config doesn't have).
* The provider Test checks that a key works, not that it has credit; billing errors show as the provider's message.

## 7. Manual check (clean machine)
1. First launch with no keys: Settings opens on Models. Paste a Groq key, Save and apply, press Test → "Works".
2. Back to chat: the picker lists Groq models; send a message; reply arrives.
3. Switch to another provider mid-chat, send again; reopen the chat later and see the same model selected.
4. Break a key, send a message → error with Switch model; fix the key in Settings, retry.
5. Email: fill in Gmail + app password, Send test email; then ask the assistant to email you and approve.
6. Set another output folder, Test, Save; create a file and check it lands there.
7. Restart the app: keys are still there (shown as "Key saved"), nothing is displayed in plain text.
