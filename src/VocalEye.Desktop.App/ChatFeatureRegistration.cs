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
        services.AddChatApiClient(backendBaseUrl);

        // ChatService (the typed HttpClient registered above) also provides GET /api/tools and GET /api/models.
        services.AddTransient<IToolCatalogService>(sp => (IToolCatalogService)sp.GetRequiredService<IChatService>());
        services.AddTransient<IModelCatalogService>(sp => (IModelCatalogService)sp.GetRequiredService<IChatService>());

        services.AddTransient<IBackendInfoService>(sp => (IBackendInfoService)sp.GetRequiredService<IChatService>());

        services.AddSingleton<IDialogService, WpfDialogService>();
        services.AddSingleton<IShellLauncher, WpfShellLauncher>();
        services.AddSingleton<IFolderPicker, WpfFolderPicker>();

        // Phase 4: settings, secrets (DPAPI), email test, folder probe, backend environment + restart.
        services.AddSingleton<ISettingsStore, JsonFileSettingsStore>();
        services.AddSingleton<ISecretStore, DpapiSecretStore>();
        services.AddSingleton<IEmailTester, SmtpEmailTester>();
        services.AddSingleton<IFolderProbe, DirectoryFolderProbe>();
        services.AddSingleton<IBackendEnvironmentApplier, BackendEnvironmentApplier>();
        services.AddSingleton<IBackendRestarter, BackendRestarter>();

        services.AddSingleton<ChatViewModel>();
        services.AddSingleton<SettingsViewModel>();
        return services;
    }
}
