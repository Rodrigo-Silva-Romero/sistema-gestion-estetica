using MailKit.Net.Smtp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using Services.Interfaces;

namespace Services.Services
{
    public class ServicioEmail : IServicioEmail
    {
        private readonly IConfiguration _config;
        private readonly ILogger<ServicioEmail> _logger;

        public ServicioEmail(IConfiguration config, ILogger<ServicioEmail> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task EnviarEmailAsync(string destinatario, string asunto, string mensajeHtml)
        {
            if (!_config.GetValue<bool>("Features:EnableEmailSending"))
            {
                _logger.LogInformation("Email omitido en modo local/demo. Destinatario: {Destinatario}, asunto: {Asunto}", destinatario, asunto);
                return;
            }

            string remitente = _config["EmailSettings:Remitente"] ?? string.Empty;
            string servidor = _config["EmailSettings:Servidor"] ?? string.Empty;
            string usuario = _config["EmailSettings:Usuario"] ?? string.Empty;
            string password = _config["EmailSettings:Password"] ?? string.Empty;
            string puertoConfigurado = _config["EmailSettings:Puerto"] ?? "587";

            if (string.IsNullOrWhiteSpace(remitente) ||
                string.IsNullOrWhiteSpace(servidor) ||
                string.IsNullOrWhiteSpace(usuario) ||
                string.IsNullOrWhiteSpace(password) ||
                !int.TryParse(puertoConfigurado, out int puerto))
            {
                _logger.LogWarning("Email habilitado pero la configuración SMTP está incompleta. No se envió el correo.");
                return;
            }

            var email = new MimeMessage();
            email.From.Add(MailboxAddress.Parse(remitente));
            email.To.Add(MailboxAddress.Parse(destinatario));
            email.Subject = asunto;
            email.Body = new BodyBuilder { HtmlBody = mensajeHtml }.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(servidor, puerto, MailKit.Security.SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync(usuario, password);
            await smtp.SendAsync(email);
            await smtp.DisconnectAsync(true);
        }

        public Task EnviarRecordatorioReserva(string emailDestino, DateTime fechaReserva, string nombreCliente)
        {
            if (string.IsNullOrWhiteSpace(emailDestino))
            {
                return Task.CompletedTask;
            }

            string asunto = "Recordatorio de tu cita";
            string cuerpo = $"Hola {nombreCliente}, te recordamos que tenés una reserva el {fechaReserva:dd/MM/yyyy} a las {fechaReserva:HH:mm}.";
            return EnviarEmailAsync(emailDestino, asunto, cuerpo);
        }
    }
}
