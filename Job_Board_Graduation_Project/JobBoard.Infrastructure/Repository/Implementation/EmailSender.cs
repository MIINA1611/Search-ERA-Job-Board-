using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity.UI.Services;
using MailKit.Net.Smtp; // لازم تستدعي دول هنا
using MimeKit;
using Microsoft.Extensions.Configuration;


namespace JobBoard.Infrastructure.Repository.Implementation
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;

        public EmailSender(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            // 1. إعداد هيكل الإيميل
            var emailToSend = new MimeMessage();
            emailToSend.From.Add(MailboxAddress.Parse("minaaymn3748@gmail.com")); // إيميلك الشخصي
            emailToSend.To.Add(MailboxAddress.Parse(email)); // إيميل المستلم
            emailToSend.Subject = subject;
            emailToSend.Body = new TextPart(MimeKit.Text.TextFormat.Html) { Text = htmlMessage };

            // 2. إرسال الإيميل عبر سيرفر Gmail
            using (var emailClient = new SmtpClient())
            {
                // الاتصال بالسيرفر smtp.gmail.com عبر المنفذ 587
                var host = _configuration["EmailSettings:Host"];
                var port = int.Parse(_configuration["EmailSettings:Port"] ?? "587"); // تحويل البورت لـ int
                var emailProject = _configuration["EmailSettings:Email"];
                var password = _configuration["EmailSettings:Password"];

                // 2. استخدام المتغيرات بدلاً من القيم الثابتة
                await emailClient.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.StartTls);
                await emailClient.AuthenticateAsync(emailProject, password);

                await emailClient.SendAsync(emailToSend);

                // قطع الاتصال بشكل آمن
                await emailClient.DisconnectAsync(true);
            }
        }
    }
}
