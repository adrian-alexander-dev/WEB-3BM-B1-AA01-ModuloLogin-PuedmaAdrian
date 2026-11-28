using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ModuloLogin.Datos
{
    // Crea los roles y el administrador inicial cuando arranca la aplicacion
    public static class DbSeeder
    {
        public const string RolCliente = "Cliente";
        public const string RolAdministrador = "Administrador";

        public static async Task InicializarAsync(IServiceProvider servicios, IConfiguration configuracion, ILogger logger)
        {
            // Aplica las migraciones pendientes (crea la base si no existe)
            var contexto = servicios.GetRequiredService<AppDbContext>();
            await contexto.Database.MigrateAsync();

            var roleManager = servicios.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = servicios.GetRequiredService<UserManager<ApplicationUser>>();

            // 1. Crear los roles si no existen
            string[] roles = { RolCliente, RolAdministrador };
            foreach (var rol in roles)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2. Crear el administrador inicial
            // El correo y la contraseña se leen de la configuracion (User Secrets), no estan en el codigo
            string? emailAdmin = configuracion["Admin:Email"];
            string? passwordAdmin = configuracion["Admin:Password"];

            if (string.IsNullOrEmpty(emailAdmin) || string.IsNullOrEmpty(passwordAdmin))
            {
                logger.LogWarning("No se configuro Admin:Email o Admin:Password, no se creo el administrador inicial.");
                return;
            }

            var admin = await userManager.FindByEmailAsync(emailAdmin);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = emailAdmin,
                    Email = emailAdmin,
                    Nombre = "Administrador",
                    EmailConfirmed = true
                };

                var resultado = await userManager.CreateAsync(admin, passwordAdmin);
                if (!resultado.Succeeded)
                {
                    logger.LogError("No se pudo crear el administrador: {Errores}",
                        string.Join(", ", resultado.Errors.Select(e => e.Description)));
                    return;
                }

                await userManager.AddToRoleAsync(admin, RolAdministrador);
                logger.LogInformation("Administrador inicial creado.");
            }
        }
    }
}
