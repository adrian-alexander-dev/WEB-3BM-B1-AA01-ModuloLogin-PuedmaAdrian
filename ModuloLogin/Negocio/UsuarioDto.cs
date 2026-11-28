namespace ModuloLogin.Negocio
{
    // Datos del usuario que se muestran en las vistas (sin la contraseña ni datos internos)
    public class UsuarioDto
    {
        public string Id { get; set; } = "";
        public string Nombre { get; set; } = "";
        public string Email { get; set; } = "";
        public string Rol { get; set; } = "";
        public bool Habilitado { get; set; }
        public bool Bloqueado { get; set; }
    }
}
