
using System.Net;
using System.Net.Mail;

namespace EnergyAccounting.Api.Services;

public sealed class EmailNotificationService
{
    private readonly IConfiguration _configuration;

    public EmailNotificationService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<bool> SendAsync(
        string? recipient,
        string subject,
        string body)
    {
        var section = _configuration.GetSection("Smtp");

        string? host = section["Host"];
        string? from = section["From"];

        if (string.IsNullOrWhiteSpace(recipient) ||
            string.IsNullOrWhiteSpace(host) ||
            string.IsNullOrWhiteSpace(from))
        {
            return false;
        }

        int port = int.TryParse(section["Port"], out var parsedPort)
            ? parsedPort
            : 587;

        using var message = new MailMessage(from, recipient, subject, body);

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = bool.TryParse(section["EnableSsl"], out var ssl)
                ? ssl
                : true,

            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        string? username = section["Username"];
        string? password = section["Password"];

        if (!string.IsNullOrWhiteSpace(username))
        {
            client.Credentials = new NetworkCredential(
                username,
                password ?? string.Empty);
        }

        await client.SendMailAsync(message);

        return true;
    }
}
