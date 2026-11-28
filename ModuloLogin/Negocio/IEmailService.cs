namespace ModuloLogin.Negocio
{
    // Interfaz para enviar correos. La capa de negocio solo conoce esta interfaz,
    // la implementacion real (SMTP) esta en la carpeta Infraestructura.
    public interface IEmailService
    {
        Task EnviarCorreoAsync(string destinatario, string asunto, string cuerpoHtml);
    }
}
