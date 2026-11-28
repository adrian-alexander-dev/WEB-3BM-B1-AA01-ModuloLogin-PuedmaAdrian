using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ModuloLogin.Datos
{
    // Contexto de la base de datos. IdentityDbContext ya crea las tablas
    // de usuarios, roles, claims, etc. (AspNetUsers, AspNetRoles...)
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
    }
}
