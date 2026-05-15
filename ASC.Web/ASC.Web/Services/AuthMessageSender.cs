using ASC.Web.Configuration;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ASC.Web.Services
{
    public class AuthMessageSender : IEmailSender, ISmsSender, Microsoft.AspNetCore.Identity.UI.Services.IEmailSender
    {
        private readonly EmailSettings _emailSettings;
        private readonly ILogger<AuthMessageSender> _logger;

        public AuthMessageSender(
            IOptions<EmailSettings> emailSettings,
            ILogger<AuthMessageSender> logger)
        {
            _emailSettings = emailSettings.Value;
            _logger = logger;
        }

        public async Task SendEmailAsync(string email, string subject, string message)
        {
            var smtpUser = string.IsNullOrWhiteSpace(_emailSettings.SmtpUser)
                ? _emailSettings.SenderEmail
                : _emailSettings.SmtpUser;

            var smtpPassword = string.IsNullOrWhiteSpace(_emailSettings.SmtpPassword)
                ? _emailSettings.SenderPassword
                : _emailSettings.SmtpPassword;

            if (string.IsNullOrWhiteSpace(_emailSettings.SmtpServer) ||
                string.IsNullOrWhiteSpace(_emailSettings.SenderEmail) ||
                string.IsNullOrWhiteSpace(smtpPassword) ||
                _emailSettings.SenderEmail == "your-email@gmail.com" ||
                smtpPassword == "your-gmail-app-password")
            {
                _logger.LogWarning("Email sending skipped because SMTP settings are not configured. Recipient: {Recipient}, Subject: {Subject}", email, subject);
                return;
            }

            try
            {
                var emailMessage = new MimeMessage();

                emailMessage.From.Add(new MailboxAddress(
                    _emailSettings.SenderName,
                    _emailSettings.SenderEmail));

                emailMessage.To.Add(MailboxAddress.Parse(email));
                emailMessage.Subject = subject;

                emailMessage.Body = new TextPart("html")
                {
                    Text = message
                };

                using var client = new SmtpClient();

                await client.ConnectAsync(
                    _emailSettings.SmtpServer,
                    _emailSettings.SmtpPort,
                    _emailSettings.EnableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None);

                await client.AuthenticateAsync(smtpUser, smtpPassword);

                await client.SendAsync(emailMessage);

                await client.DisconnectAsync(true);

                _logger.LogInformation("Email sent successfully. Recipient: {Recipient}, Subject: {Subject}", email, subject);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Email sending failed. Recipient: {Recipient}, Subject: {Subject}", email, subject);
            }
        }

        public Task SendSmsAsync(string number, string message)
        {
            return Task.CompletedTask;
        }
    }
}
