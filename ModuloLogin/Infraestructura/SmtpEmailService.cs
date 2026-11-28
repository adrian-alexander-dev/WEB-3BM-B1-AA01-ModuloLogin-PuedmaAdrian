using System.Net;
using System.Net.Mail;
using ModuloLogin.Negocio;

namespace ModuloLogin.Infraestructura
{
    // Envia correos reales por SMTP (por ejemplo Gmail con contraseña de aplicacion).
    // Los datos del servidor y la clave se leen de User Secrets, nunca del codigo.
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _configuracion;

        public SmtpEmailService(IConfiguration configuracion)
        {
            _configuracion = configuracion;
        }

        public async Task EnviarCorreoAsync(string destinatario, string asunto, string cuerpoHtml)
        {
            string? host = _configuracion["Smtp:Host"];
            string? puerto = _configuracion["Smtp:Port"];
            string? usuario = _configuracion["Smtp:User"];
            string? clave = _configuracion["Smtp:Pass"];
            string? remitente = _configuracion["Smtp:From"];

            if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(puerto) ||
                string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(clave))
            {
                throw new InvalidOperationException("Falta configurar Smtp:Host, Smtp:Port, Smtp:User o Smtp:Pass en User Secrets.");
            }

            // Si no se puso un remitente se usa el mismo correo de la cuenta SMTP
            if (string.IsNullOrEmpty(remitente))
            {
                remitente = usuario;
            }

            using var cliente = new SmtpClient(host, int.Parse(puerto));
            cliente.EnableSsl = true;
            cliente.Credentials = new NetworkCredential(usuario, clave);

            using var mensaje = new MailMessage(remitente, destinatario, asunto, cuerpoHtml);
            mensaje.IsBodyHtml = true;

            await cliente.SendMailAsync(mensaje);
        }
    }
}
