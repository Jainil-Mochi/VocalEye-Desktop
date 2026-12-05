using Microsoft.Extensions.DependencyInjection;
using VocalEye.Desktop.ApiClient;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.Backend;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Infrastructure;

namespace VocalEye.Desktop.App;

public static class ChatFeatureRegistration
{
    /// <summary>
    /// Call once from the existing service registration (same IServiceCollection as Phase 1):
    /// <c>services.AddChatFeature(new Uri(configuration["Backend:BaseUrl"]!));</c>
    /// Registers chat, tools and approvals (Phases 2-3) and settings, secrets and the model picker (Phase 4).
    /// </summary>
    public static IServiceCollection AddChatFeature(this IServiceCollection services, Uri backendBaseUrl)
    {
        // Apply the saved theme right now, before the first window exists, so the app starts in the theme the user
        // chose (Dark, Light or Match Windows) instead of flashing or staying on a default. The same instance is
        // registered below, so later changes in Settings → General reuse it.
        var saved = new JsonFileSettingsStore().LoadAsync().GetAwaiter().GetResult();
        MotionSettings.Mode = saved.Motion;
        var theme = new ThemeService();
        theme.Apply(saved.Theme);
        services.AddSingleton(theme);
        services.AddSingleton<IThemeService>(theme);

        services.AddChatApiClient(backendBaseUrl);

        // ChatService (the typed HttpClient registered above) also provides GET /api/tools and GET /api/models.
        services.AddTransient<IToolCatalogService>(sp => (IToolCatalogService)sp.GetRequiredService<IChatService>());
        services.AddTransient<IModelCatalogService>(sp => (IModelCatalogService)sp.GetRequiredService<IChatService>());

        services.AddTransient<IBackendInfoService>(sp => (IBackendInfoService)sp.GetRequiredService<IChatService>());

        // In-app dialogs and toasts (the window shows them as overlays). WpfDialogService (Windows message box) is no longer used.
        services.AddSingleton<DialogCenter>();
        services.AddSingleton<IDialogService>(sp => sp.GetRequiredService<DialogCenter>());
        services.AddSingleton<IRichDialogService>(sp => sp.GetRequiredService<DialogCenter>());
        services.AddSingleton<ToastCenter>();
        services.AddSingleton<IToastService>(sp => sp.GetRequiredService<ToastCenter>());
        services.AddSingleton<IShellLauncher, WpfShellLauncher>();
        services.AddSingleton<IClipboardService, WpfClipboardService>();
        services.AddSingleton<IFolderPicker, WpfFolderPicker>();

        // Phase 4: settings, secrets (DPAPI), email test, folder probe, backend environment + restart.
        services.AddSingleton<ISettingsStore, JsonFileSettingsStore>();
        services.AddSingleton<ISecretStore, DpapiSecretStore>();
        services.AddSingleton<IEmailTester, SmtpEmailTester>();
        services.AddSingleton<IFolderProbe, DirectoryFolderProbe>();
        services.AddSingleton<IBackendEnvironmentApplier, BackendEnvironmentApplier>();
        services.AddSingleton<IBackendRestarter, BackendRestarter>();

        // Phase 5: desktop experience (theme, tray, hotkey, notifications, window position).
        services.AddSingleton<TrayService>();
        services.AddSingleton<INotificationService>(sp => sp.GetRequiredService<TrayService>());
        services.AddSingleton<WindowShell>();
        services.AddSingleton<IWindowShell>(sp => sp.GetRequiredService<WindowShell>());
        services.AddSingleton<IShellPreferencesApplier>(sp => sp.GetRequiredService<WindowShell>());
        services.AddSingleton<IAppActivity>(sp => sp.GetRequiredService<WindowShell>());
        services.AddSingleton<IDesignLabLauncher, DesignLabLauncher>();
        services.AddSingleton<PreferencesViewModel>();

        services.AddSingleton<ChatViewModel>();
        services.AddSingleton<SettingsViewModel>();
        return services;
    }
}
