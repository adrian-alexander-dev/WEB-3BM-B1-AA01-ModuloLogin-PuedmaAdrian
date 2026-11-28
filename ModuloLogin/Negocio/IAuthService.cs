namespace ModuloLogin.Negocio
{
    public interface IAuthService
    {
        Task<Resultado> RegistrarAsync(string nombre, string email, string password);

        Task<Resultado> IniciarSesionAsync(string email, string password, bool recordarme);

        Task CerrarSesionAsync();

        // urlRestablecer es la direccion de la pagina para crear la nueva contraseña
        Task SolicitarRecuperacionAsync(string email, string urlRestablecer);

        Task<Resultado> RestablecerContrasenaAsync(string userId, string token, string nuevaPassword);

        Task<UsuarioDto?> ObtenerPerfilAsync(string userId);

        Task<Resultado> CambiarContrasenaAsync(string userId, string passwordActual, string passwordNueva);
    }
}
