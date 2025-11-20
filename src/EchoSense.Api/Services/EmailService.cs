using System.Net.Mail;
using EchoSense.Shared.Data;

namespace EchoSense.Api.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly EchoSenseDbContext _db;

    public EmailService(IConfiguration config, EchoSenseDbContext db)
    {
        _config = config;
        _db = db;
    }

    public Task SendEmailAsync(string toEmail, string subject, string htmlBody, IEnumerable<string>? attachmentPaths = null)
    {
        // Default to pickup directory so devs get .eml files without SMTP creds
        var pickupDir = _config["Email:PickupDirectory"] ?? Path.Combine(Directory.GetCurrentDirectory(), "emails");
        Directory.CreateDirectory(pickupDir);

        using var message = new MailMessage();
        message.To.Add(new MailAddress(toEmail));
        var from = _config["Email:From"] ?? "no-reply@echosense.local";
        message.From = new MailAddress(from);
        message.Subject = string.IsNullOrWhiteSpace(subject) ? "EchoSense Report" : subject;
        message.Body = string.IsNullOrWhiteSpace(htmlBody) ? "Attached is your requested report." : htmlBody;
        message.IsBodyHtml = true;

        if (attachmentPaths != null)
        {
            foreach (var path in attachmentPaths)
            {
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                {
                    message.Attachments.Add(new Attachment(path));
                }
            }
        }

        using var client = new SmtpClient
        {
            DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
            PickupDirectoryLocation = pickupDir
        };
        client.Send(message);
        return Task.CompletedTask;
    }
}
