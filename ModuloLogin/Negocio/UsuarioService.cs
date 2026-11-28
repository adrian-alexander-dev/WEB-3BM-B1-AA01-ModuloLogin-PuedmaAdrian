using Microsoft.AspNetCore.Identity;
using ModuloLogin.Datos;

namespace ModuloLogin.Negocio
{
    public class UsuarioService : IUsuarioService
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UsuarioService(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<List<UsuarioDto>> ListarUsuariosAsync()
        {
            var lista = new List<UsuarioDto>();
            var usuarios = _userManager.Users.OrderBy(u => u.Email).ToList();

            foreach (var usuario in usuarios)
            {
                var roles = await _userManager.GetRolesAsync(usuario);

                lista.Add(new UsuarioDto
                {
                    Id = usuario.Id,
                    Nombre = usuario.Nombre,
                    Email = usuario.Email ?? "",
                    Rol = roles.FirstOrDefault() ?? "",
                    Habilitado = usuario.Habilitado,
                    Bloqueado = usuario.LockoutEnd != null && usuario.LockoutEnd > DateTimeOffset.UtcNow
                });
            }

            return lista;
        }

        public async Task<Resultado> CambiarRolAsync(string userId, string nuevoRol)
        {
            // Solo se permiten estos dos roles
            if (nuevoRol != DbSeeder.RolCliente && nuevoRol != DbSeeder.RolAdministrador)
            {
                return Resultado.Error("Rol no valido.");
            }

            var usuario = await _userManager.FindByIdAsync(userId);
            if (usuario == null)
            {
                return Resultado.Error("Usuario no encontrado.");
            }

            var rolesActuales = await _userManager.GetRolesAsync(usuario);
            if (rolesActuales.Contains(nuevoRol))
            {
                return Resultado.Error("El usuario ya tiene ese rol.");
            }

            // No dejar al sistema sin administradores
            if (nuevoRol == DbSeeder.RolCliente && await EsUltimoAdministradorActivo(usuario))
            {
                return Resultado.Error("No se puede quitar el rol al ultimo administrador activo.");
            }

            // Cada usuario tiene un solo rol: quitamos los actuales y ponemos el nuevo
            await _userManager.RemoveFromRolesAsync(usuario, rolesActuales);
            await _userManager.AddToRoleAsync(usuario, nuevoRol);

            // Nota: la cookie del usuario se actualiza con el nuevo rol cuando pasa el
            // ValidationInterval configurado en Program.cs (1 minuto) o cuando vuelve a iniciar sesion
            return Resultado.Ok();
        }

        public async Task<Resultado> CambiarEstadoAsync(string userId, bool habilitar)
        {
            var usuario = await _userManager.FindByIdAsync(userId);
            if (usuario == null)
            {
                return Resultado.Error("Usuario no encontrado.");
            }

            if (!habilitar && await EsUltimoAdministradorActivo(usuario))
            {
                return Resultado.Error("No se puede deshabilitar al ultimo administrador activo.");
            }

            usuario.Habilitado = habilitar;
            await _userManager.UpdateAsync(usuario);

            if (!habilitar)
            {
                // Cambiar el SecurityStamp invalida las cookies que el usuario ya tenia,
                // asi se le cierra la sesion aunque este conectado
                await _userManager.UpdateSecurityStampAsync(usuario);
            }

            return Resultado.Ok();
        }

        // Quita el bloqueo temporal por intentos fallidos sin esperar los 5 minutos
        public async Task<Resultado> DesbloquearAsync(string userId)
        {
            var usuario = await _userManager.FindByIdAsync(userId);
            if (usuario == null)
            {
                return Resultado.Error("Usuario no encontrado.");
            }

            await _userManager.SetLockoutEndDateAsync(usuario, null);
            await _userManager.ResetAccessFailedCountAsync(usuario);
            return Resultado.Ok();
        }

        private async Task<bool> EsUltimoAdministradorActivo(ApplicationUser usuario)
        {
            if (!usuario.Habilitado || !await _userManager.IsInRoleAsync(usuario, DbSeeder.RolAdministrador))
            {
                return false;
            }

            var administradores = await _userManager.GetUsersInRoleAsync(DbSeeder.RolAdministrador);
            int activos = administradores.Count(a => a.Habilitado);
            return activos <= 1;
        }
    }
}
