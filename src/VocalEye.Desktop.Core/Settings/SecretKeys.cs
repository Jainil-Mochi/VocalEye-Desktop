namespace VocalEye.Desktop.Core.Settings;

public static class SecretKeys
{
    public const string EmailPassword = "email:password";
    public static string Provider(string providerId) => $"provider:{providerId.ToLowerInvariant()}";
}
