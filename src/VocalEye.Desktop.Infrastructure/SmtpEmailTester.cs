using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;

namespace VocalEye.Desktop.Infrastructure;

/// <summary>
/// Sends one test email from the configured address to itself, so the user knows the SMTP settings work before the
/// assistant tries to use them. Port 465 uses implicit TLS; other ports use STARTTLS (or no encryption if unticked).
/// </summary>
public sealed class SmtpEmailTester : IEmailTester
{
    public async Task<string?> SendTestAsync(EmailSettings settings, string password, CancellationToken cancellationToken)
    {
        if (!settings.IsConfigured) return "Enter the SMTP server and the From address first.";

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(settings.FromName ?? string.Empty, settings.FromAddress!.Trim()));
            message.To.Add(MailboxAddress.Parse(settings.FromAddress!.Trim()));
            message.Subject = "VocalEye test email";
            message.Body = new TextPart("plain") { Text = "This is a test email from VocalEye Desktop. Your email settings work." };

            var security = settings.Port == 465 ? SecureSocketOptions.SslOnConnect
                         : settings.UseStartTls ? SecureSocketOptions.StartTls
                         : SecureSocketOptions.None;

            using var client = new SmtpClient { Timeout = 20_000 };
            await client.ConnectAsync(settings.Host!.Trim(), settings.Port, security, cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(settings.Username))
                await client.AuthenticateAsync(settings.Username.Trim(), password, cancellationToken).ConfigureAwait(false);

            await client.SendAsync(message, cancellationToken).ConfigureAwait(false);
            await client.DisconnectAsync(true, cancellationToken).ConfigureAwait(false);
            return null;
        }
        catch (OperationCanceledException) { throw; }
        catch (FormatException) { return "The From address isn't a valid email address."; }
        catch (AuthenticationException)
        {
            return "The server rejected the login. For Gmail, use an app password (2-Step Verification must be on), "
                 + "the full Gmail address as the user name, and no spaces in the password.";
        }
        catch (SslHandshakeException ex)
        {
            return "The secure connection failed (" + ex.Message + "). Check the port: 587 with STARTTLS ticked, or 465.";
        }
        catch (SmtpCommandException ex)
        {
            return $"The server said no ({(int)ex.StatusCode}): {ex.Message}";
        }
        catch (SmtpProtocolException ex)
        {
            return "The server closed the connection: " + ex.Message + " Check the server name, port and the STARTTLS box.";
        }
        catch (Exception ex) when (ex is IOException or System.Net.Sockets.SocketException or InvalidOperationException or TimeoutException)
        {
            return "Couldn't reach the mail server: " + ex.Message;
        }
    }
}
