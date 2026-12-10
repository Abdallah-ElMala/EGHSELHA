using System;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WebCarWash.Application.Interfaces;

namespace WebCarWash.Infrastructure.Services
{
    public class EmailService : IEmailService
    {
        private static readonly HttpClient HttpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(8)
        };

        private readonly ILogger<EmailService> _logger;
        private readonly IConfiguration _configuration;

        public EmailService(ILogger<EmailService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlMessage)
        {
            var smtpSection = _configuration.GetSection("Smtp");
            var brevoSection = _configuration.GetSection("Brevo");

            var brevoApiKey = Environment.GetEnvironmentVariable("BREVO_API_KEY") ?? brevoSection["ApiKey"];
            var defaultFromEmail = brevoSection["FromEmail"] ?? smtpSection["FromEmail"] ?? "no-reply@eghselha.com";
            var defaultFromName = brevoSection["FromName"] ?? smtpSection["FromName"] ?? "EGHSELHA";

            // 1. Prefer Brevo HTTPS API (port 443) when configured — works on hosts that block outbound SMTP ports (587/465)
            if (!string.IsNullOrWhiteSpace(brevoApiKey))
            {
                try
                {
                    var payload = new
                    {
                        sender = new { name = defaultFromName, email = defaultFromEmail },
                        to = new[] { new { email = toEmail } },
                        subject,
                        htmlContent = htmlMessage
                    };

                    using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
                    request.Headers.Add("api-key", brevoApiKey.Trim());
                    request.Headers.Add("accept", "application/json");
                    request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

                    using var response = await HttpClient.SendAsync(request);
                    if (response.IsSuccessStatusCode)
                    {
                        _logger.LogInformation("Email sent successfully via Brevo HTTPS API to {ToEmail} with subject '{Subject}'", toEmail, subject);
                        return true;
                    }

                    var errorBody = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("Brevo HTTPS API returned {StatusCode} for {ToEmail}: {Body}", (int)response.StatusCode, toEmail, errorBody);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send email via Brevo HTTPS API to {ToEmail}. Falling back to SMTP if configured.", toEmail);
                }
            }

            // 2. Fallback to standard SMTP delivery when configured
            var smtpHost = smtpSection["Host"];
            var smtpPort = int.TryParse(smtpSection["Port"], out var port) ? port : 587;
            var smtpUser = smtpSection["Username"];
            var smtpPass = smtpSection["Password"];
            var fromEmail = smtpSection["FromEmail"] ?? defaultFromEmail;
            var fromName = smtpSection["FromName"] ?? defaultFromName;

            if (!string.IsNullOrWhiteSpace(smtpHost) && !string.IsNullOrWhiteSpace(smtpUser) && !string.IsNullOrWhiteSpace(smtpPass))
            {
                try
                {
                    using var client = new SmtpClient(smtpHost, smtpPort)
                    {
                        Credentials = new NetworkCredential(smtpUser, smtpPass),
                        EnableSsl = !bool.TryParse(smtpSection["EnableSsl"], out var enableSsl) || enableSsl,
                        Timeout = 6000 // 6s timeout so blocked SMTP ports fail fast
                    };

                    using var mailMessage = new MailMessage
                    {
                        From = new MailAddress(fromEmail, fromName),
                        Subject = subject,
                        Body = htmlMessage,
                        IsBodyHtml = true
                    };
                    mailMessage.To.Add(toEmail);

                    await client.SendMailAsync(mailMessage);
                    _logger.LogInformation("Email sent successfully via SMTP to {ToEmail} with subject '{Subject}'", toEmail, subject);
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send email via SMTP to {ToEmail}. Falling back to simulation.", toEmail);
                }
            }

            // In development or when email transport is unavailable, log clearly for diagnostics
            _logger.LogInformation("\n================== [EGHSELHA EMAIL SERVICE SIMULATION] ==================\n" +
                                   "TO: {ToEmail}\n" +
                                   "SUBJECT: {Subject}\n" +
                                   "BODY:\n{Body}\n" +
                                   "=========================================================================\n",
                                   toEmail, subject, htmlMessage);

            return false;
        }
    }
}
