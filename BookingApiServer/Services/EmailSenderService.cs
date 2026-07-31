using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace BookingApiServer.Services;

public class EmailSenderService(IConfiguration config, ILogger<EmailSenderService> logger)
{
    public Task SendRegistrationCodeAsync(string toEmail, string code) =>
        SendAsync(toEmail, "Подтверждение почты", $"""
            <h2>Добро пожаловать!</h2>
            <p>Ваш код подтверждения:</p>
            <p style="font-size:32px;font-weight:bold;letter-spacing:8px;font-family:monospace">{code}</p>
            {Footer("Введите код в течение 2-х минут. Если вы не регистрировались, игнорируйте это письмо.")}
            """);

    public Task SendEmailChangeCodeAsync(string toEmail, string code) =>
        SendAsync(toEmail, "Изменение почты", $"""
            <h2>Запрос на изменение почты</h2>
            <p>Используйте следующий код подтверждения:</p>
            <p style="font-size:32px;font-weight:bold;letter-spacing:8px;font-family:monospace">{code}</p>
            {Footer("Введите код в течение 2-х минут. Если вы ничего не запрашивали, игнорируйте это письмо.")}
            """);

    private async Task SendAsync(string toEmail, string subject, string htmlBody)
    {
        var smtp   = config.GetSection("Smtp");
        var host   = smtp["Host"]!;
        var port   = int.Parse(smtp["Port"]!);
        var user   = smtp["User"]!;
        var pass   = smtp["Password"]!;
        var from   = smtp["From"]!;
        var useSsl = bool.Parse(smtp["UseSsl"] ?? "false");

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(from));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlBody };

        using var client = new SmtpClient();
        var secure = useSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable;
        await client.ConnectAsync(host, port, secure);
        await client.AuthenticateAsync(user, pass);
        await client.SendAsync(message);
        await client.DisconnectAsync(quit: true);

        logger.LogInformation("Email '{Subject}' sent to {Email}", subject, toEmail);
    }

    private static string Footer(string note) => $"""
        <p style="color:#6b7280;font-size:13px;font-family:sans-serif">{note}</p>
        """;
}