using Microsoft.AspNetCore.Identity;

namespace ModuloLogin.Datos
{
    // Usuario del sistema. Hereda de IdentityUser que ya trae Email, PasswordHash, etc.
    // Solo le agregamos el nombre y si la cuenta esta habilitada.
    public class ApplicationUser : IdentityUser
    {
        public string Nombre { get; set; } = "";

        public bool Habilitado { get; set; } = true;
    }
}
