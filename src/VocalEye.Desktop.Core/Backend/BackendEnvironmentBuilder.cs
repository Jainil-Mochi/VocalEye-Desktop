using System.Globalization;
using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.Core.Backend;

/// <summary>
/// Maps saved settings and secrets to the backend's configuration keys, written as environment variables
/// with a double underscore for each colon. Only values the user actually set are emitted, so the
/// backend's own defaults stay in force for everything else.
/// </summary>
public static class BackendEnvironmentBuilder
{
    public static Dictionary<string, string> Build(AppSettings settings, IReadOnlyDictionary<string, string> secrets)
    {
        var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var provider in ProviderCatalog.All.Where(p => p.RequiresApiKey))
            if (secrets.TryGetValue(SecretKeys.Provider(provider.Id), out var key) && !string.IsNullOrWhiteSpace(key))
                env[$"Llm__Providers__{provider.Id}__ApiKey"] = key.Trim();

        if (!string.IsNullOrWhiteSpace(settings.OllamaEndpoint))
            env["Llm__Providers__ollama__Endpoint"] = settings.OllamaEndpoint.Trim();

        if (!string.IsNullOrWhiteSpace(settings.DefaultProvider) && !string.IsNullOrWhiteSpace(settings.DefaultModel))
        {
            env["Llm__Default__Provider"] = settings.DefaultProvider.Trim();
            env["Llm__Default__Model"] = settings.DefaultModel.Trim();
        }

        if (!string.IsNullOrWhiteSpace(settings.OutputDirectory))
            env["Tools__Output__OutputDirectory"] = settings.OutputDirectory.Trim();

        env["Tools__Desktop__ExecuteLocally"] = settings.DesktopCommandsEnabled ? "true" : "false";
        foreach (var app in settings.CustomAllowedApps.Where(a => !string.IsNullOrWhiteSpace(a.Name) && !string.IsNullOrWhiteSpace(a.Executable)))
            env[$"Tools__Desktop__AllowedApps__{app.Name.Trim()}"] = app.Executable.Trim();

        var email = settings.Email;
        if (email.IsConfigured)
        {
            env["Tools__Email__Host"] = email.Host!.Trim();
            env["Tools__Email__Port"] = email.Port.ToString(CultureInfo.InvariantCulture);
            env["Tools__Email__UseStartTls"] = email.UseStartTls ? "true" : "false";
            env["Tools__Email__FromAddress"] = email.FromAddress!.Trim();
            if (!string.IsNullOrWhiteSpace(email.FromName)) env["Tools__Email__FromName"] = email.FromName.Trim();
            if (!string.IsNullOrWhiteSpace(email.Username)) env["Tools__Email__Username"] = email.Username.Trim();
            if (secrets.TryGetValue(SecretKeys.EmailPassword, out var password) && !string.IsNullOrEmpty(password))
                env["Tools__Email__Password"] = password;

            var domains = email.AllowedRecipientDomains.Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d.Trim()).ToList();
            for (var i = 0; i < domains.Count; i++)
                env[$"Tools__Email__AllowedRecipientDomains__{i}"] = domains[i];
        }

        return env;
    }
}
