using System.IO;
using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace DisasterRescueSystem.Services;

public interface IEmailSender
{
    Task SendSignInCodeAsync(string recipient, string code, TimeSpan expiresIn);
}

public sealed class EmailDeliveryException : Exception
{
    public EmailDeliveryException(string message) : base(message) { }
    public EmailDeliveryException(string message, Exception innerException) : base(message, innerException) { }
}

public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public async Task SendSignInCodeAsync(string recipient, string code, TimeSpan expiresIn)
    {
        var host = configuration["Email:Smtp:Host"];
        var username = configuration["Email:Smtp:Username"];
        var password = configuration["Email:Smtp:Password"];
        var from = configuration["Email:Smtp:From"];
        var portValue = configuration["Email:Smtp:Port"] ?? "587";
        var securityValue = configuration["Email:Smtp:Security"] ?? "StartTls";

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
            throw new EmailDeliveryException("SMTP host and sender address must be configured.");
        if (!int.TryParse(portValue, out var port) || port is < 1 or > 65535)
            throw new EmailDeliveryException("The configured SMTP port is invalid.");
        if (string.IsNullOrWhiteSpace(username) != string.IsNullOrWhiteSpace(password))
            throw new EmailDeliveryException("Both SMTP username and password must be configured together.");
        if (!Enum.TryParse<SecureSocketOptions>(securityValue, ignoreCase: true, out var security))
            throw new EmailDeliveryException("The configured SMTP security mode is invalid.");

        var message = new MimeMessage { Subject = "Your RESQNET sign-in verification code" };
        try
        {
            message.From.Add(MailboxAddress.Parse(from));
            message.To.Add(MailboxAddress.Parse(recipient));
        }
        catch (ParseException ex)
        {
            throw new EmailDeliveryException("The configured sender or recipient email address is invalid.", ex);
        }

        message.Body = new TextPart("plain")
        {
            Text = $"Your RESQNET verification code is {code}.\n\n" +
                   $"It expires in {(int)expiresIn.TotalMinutes} minutes. If you did not try to sign in, you can ignore this email."
        };

        using var client = new SmtpClient();
        try
        {
            await client.ConnectAsync(host, port, security);
            if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
                await client.AuthenticateAsync(username, password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
        catch (MailKit.Security.AuthenticationException ex)
        {
            throw new EmailDeliveryException("SMTP authentication failed.", ex);
        }
        catch (System.Security.Authentication.AuthenticationException ex)
        {
            throw new EmailDeliveryException("SMTP transport security negotiation failed.", ex);
        }
        catch (SmtpCommandException ex)
        {
            throw new EmailDeliveryException("The SMTP server rejected the verification email.", ex);
        }
        catch (SmtpProtocolException ex)
        {
            throw new EmailDeliveryException("The SMTP server returned an invalid response.", ex);
        }
        catch (SocketException ex)
        {
            throw new EmailDeliveryException("The SMTP server could not be reached.", ex);
        }
        catch (IOException ex)
        {
            throw new EmailDeliveryException("The SMTP connection failed.", ex);
        }
        catch (TimeoutException ex)
        {
            throw new EmailDeliveryException("The SMTP server did not respond in time.", ex);
        }
        catch (ArgumentException ex)
        {
            throw new EmailDeliveryException("The SMTP server configuration is invalid.", ex);
        }
    }
}
