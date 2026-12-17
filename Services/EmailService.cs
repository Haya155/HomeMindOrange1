
using System.Net;
using System.Net.Mail;

namespace HomeMindOrange1.Services;

public interface IEmailService
{
    Task<bool> SendAsync(string to, string subject, string htmlBody);
}

public class SmtpEmailService(
    IConfiguration config,
    ILogger<SmtpEmailService> logger) : IEmailService
{
    private string? Setting(string key)
    {
        return config["EmailSettings:" + key]
            ?? config["Email:" + key];
    }

    public async Task<bool> SendAsync(
        string to,
        string subject,
        string htmlBody)
    {
        var host = Setting("Host");
        var username = Setting("Username");
        var password = Setting("Password");
        var from = Setting("SenderEmail");
        var senderName = Setting("SenderName") ?? "HOMEmind";

        if (string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(from))
        {
            logger.LogError(
                "Email configuration is incomplete. Check Host, Username, Password and SenderEmail.");

            return false;
        }

        var port = int.TryParse(Setting("Port"), out var p)
            ? p
            : 587;

        try
        {
            using var client = new SmtpClient(host, port)
            {
                EnableSsl = true,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(username, password),
                Timeout = 30000,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            using var message = new MailMessage
            {
                From = new MailAddress(from, senderName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };

            message.To.Add(to);

            await client.SendMailAsync(message);

            logger.LogInformation(
                "Email successfully sent to {To}", to);

            return true;
        }
        catch (SmtpException ex)
        {
            logger.LogError(
                ex,
                "SMTP error while sending email. Status: {Status}",
                ex.StatusCode);

            return false;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected email sending error.");

            return false;
        }
    }
}
