using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace MyAcademy_IdentityEmail.Services
{
    public class SmtpMailService(IConfiguration configuration, ILogger<SmtpMailService> logger)
    {
        // Kayıt doğrulama ve şifre sıfırlama aynı SMTP ayarlarını kullanır.
        public async Task<bool> SendAsync(string recipient, string subject, string text, CancellationToken cancellationToken)
        {
            var sender = configuration["Smtp:Email"];
            var host = configuration["Smtp:Host"];
            var password = configuration["Smtp:Password"];
            if (string.IsNullOrWhiteSpace(sender) || string.IsNullOrWhiteSpace(host) ||
                string.IsNullOrWhiteSpace(password) ||
                !int.TryParse(configuration["Smtp:Port"], out int port) || port is < 1 or > 65535)
            {
                logger.LogWarning("SMTP ayarları eksik.");
                return false;
            }

            try
            {
                var message = new MimeMessage
                {
                    Subject = subject,
                    Body = new TextPart("plain") { Text = text }
                };
                message.From.Add(new MailboxAddress("Identity Postane", sender));
                message.To.Add(MailboxAddress.Parse(recipient));

                using var client = new SmtpClient();
                var security = port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
                await client.ConnectAsync(host, port, security, cancellationToken);
                await client.AuthenticateAsync(sender, password, cancellationToken);
                await client.SendAsync(message, cancellationToken);
                return true;
            }
            catch (Exception exception) when (exception is IOException or System.Net.Sockets.SocketException or FormatException
                or ArgumentException or MailKit.Security.AuthenticationException or SslHandshakeException or SmtpCommandException
                or SmtpProtocolException or NotSupportedException)
            {
                // Şifre, kod ve bağlantı gibi hassas bilgiler loglanmaz.
                logger.LogWarning("SMTP gönderimi başarısız: {ErrorType}", exception.GetType().Name);
                return false;
            }
        }
    }
}
