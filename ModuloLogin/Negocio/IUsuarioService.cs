namespace ModuloLogin.Negocio
{
    // Operaciones del administrador sobre los usuarios
    public interface IUsuarioService
    {
        Task<List<UsuarioDto>> ListarUsuariosAsync();

        Task<Resultado> CambiarRolAsync(string userId, string nuevoRol);

        Task<Resultado> CambiarEstadoAsync(string userId, bool habilitar);

        Task<Resultado> DesbloquearAsync(string userId);
    }
}
