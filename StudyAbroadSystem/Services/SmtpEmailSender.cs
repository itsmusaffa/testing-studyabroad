using System.Net;
using System.Net.Mail;
namespace StudyAbroadSystem.Services;
public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendAsync(string recipient, string subject, string body);
}
public class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(configuration["Smtp:Username"]) &&
        !string.IsNullOrWhiteSpace(configuration["Smtp:Password"]) &&
        MailAddress.TryCreate(configuration["Smtp:From"], out _);
    public async Task SendAsync(string recipient, string subject, string body)
    {
        if (!IsConfigured) throw new InvalidOperationException("Email is not configured.");
        using var message = new MailMessage(configuration["Smtp:From"]!, recipient, subject, body);
        using var client = new SmtpClient("smtp.gmail.com", 587)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(configuration["Smtp:Username"], configuration["Smtp:Password"])
        };
        // A stalled SMTP operation must not hold an account request open indefinitely.
        // Cancellation is best effort; delivery is never inferred from this timeout.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await client.SendMailAsync(message, timeout.Token);
    }
}
