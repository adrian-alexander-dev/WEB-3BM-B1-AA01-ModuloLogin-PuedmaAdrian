using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using ModuloLogin.Datos;

namespace ModuloLogin.Negocio
{
    // Aqui van las reglas de registro, login, recuperacion y perfil.
    // Usa UserManager y SignInManager de ASP.NET Core Identity (ellos se encargan del hash y los tokens).
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailService _emailService;
        private readonly ILogger<AuthService> _logger;

        private const string MensajeLoginInvalido = "Correo o contraseña incorrectos.";

        public AuthService(UserManager<ApplicationUser> userManager,
                           SignInManager<ApplicationUser> signInManager,
                           IEmailService emailService,
                           ILogger<AuthService> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<Resultado> RegistrarAsync(string nombre, string email, string password)
        {
            var usuario = new ApplicationUser
            {
                UserName = email, // usamos el correo como nombre de usuario
                Email = email,
                Nombre = nombre
            };

            // CreateAsync valida correo unico y la politica de contraseña, y guarda el hash (PBKDF2)
            var resultado = await _userManager.CreateAsync(usuario, password);
            if (!resultado.Succeeded)
            {
                return Resultado.Error(resultado.Errors.Select(e => e.Description));
            }

            // Todo usuario nuevo es Cliente. El registro publico nunca da el rol Administrador.
            await _userManager.AddToRoleAsync(usuario, DbSeeder.RolCliente);
            return Resultado.Ok();
        }

        public async Task<Resultado> IniciarSesionAsync(string email, string password, bool recordarme)
        {
            var usuario = await _userManager.FindByEmailAsync(email);
            if (usuario == null)
            {
                return Resultado.Error(MensajeLoginInvalido);
            }

            // Primero revisamos la contraseña. lockoutOnFailure = true cuenta los intentos fallidos
            var check = await _signInManager.CheckPasswordSignInAsync(usuario, password, lockoutOnFailure: true);

            if (check.IsLockedOut)
            {
                return Resultado.Error("Tu cuenta esta bloqueada temporalmente por varios intentos fallidos. Intenta de nuevo en unos minutos.");
            }

            if (!check.Succeeded)
            {
                return Resultado.Error(MensajeLoginInvalido);
            }

            if (!usuario.Habilitado)
            {
                return Resultado.Error("Tu cuenta esta deshabilitada. Contacta al administrador.");
            }

            // Si recordarme = true la cookie es persistente, si no, es cookie de sesion
            await _signInManager.SignInAsync(usuario, isPersistent: recordarme);
            return Resultado.Ok();
        }

        public async Task CerrarSesionAsync()
        {
            await _signInManager.SignOutAsync();
        }

        public async Task SolicitarRecuperacionAsync(string email, string urlRestablecer)
        {
            var usuario = await _userManager.FindByEmailAsync(email);

            // Si el correo no existe no hacemos nada, pero tampoco le decimos al usuario
            // (asi nadie puede averiguar que correos estan registrados)
            if (usuario == null || !usuario.Habilitado)
            {
                return;
            }

            // Identity genera el token y le pone vencimiento (configurado en Program.cs)
            string token = await _userManager.GeneratePasswordResetTokenAsync(usuario);

            // El token tiene caracteres como + y / que se dañan en una URL, por eso lo codificamos
            string tokenCodificado = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

            string enlace = urlRestablecer + "?userId=" + usuario.Id + "&token=" + tokenCodificado;

            string cuerpo =
                "<h2>Recuperar contraseña</h2>" +
                "<p>Hola " + System.Net.WebUtility.HtmlEncode(usuario.Nombre) + ",</p>" +
                "<p>Recibimos una solicitud para cambiar la contraseña de tu cuenta del Taller Automotriz.</p>" +
                "<p><a href=\"" + enlace + "\">Haz clic aqui para crear una nueva contraseña</a></p>" +
                "<p>El enlace vence en 5 minutos y solo se puede usar una vez.</p>" +
                "<p>Si no fuiste tu, ignora este correo.</p>";

            try
            {
                await _emailService.EnviarCorreoAsync(usuario.Email!, "Recuperar contraseña - Taller Automotriz", cuerpo);
                _logger.LogInformation("Correo de recuperacion enviado al usuario {UserId}", usuario.Id);
            }
            catch (Exception ex)
            {
                // No le mostramos el error al usuario, pero lo dejamos en el log para revisarlo
                _logger.LogError(ex, "Error al enviar el correo de recuperacion");
            }
        }

        public async Task<Resultado> RestablecerContrasenaAsync(string userId, string token, string nuevaPassword)
        {
            var usuario = await _userManager.FindByIdAsync(userId);
            if (usuario == null)
            {
                return Resultado.Error("El enlace no es valido o ya expiro.");
            }

            string tokenOriginal;
            try
            {
                tokenOriginal = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            }
            catch (FormatException)
            {
                return Resultado.Error("El enlace no es valido o ya expiro.");
            }

            // ResetPasswordAsync valida el token (vencimiento incluido) y cambia el SecurityStamp,
            // por eso el mismo token ya no sirve una segunda vez
            var resultado = await _userManager.ResetPasswordAsync(usuario, tokenOriginal, nuevaPassword);
            if (!resultado.Succeeded)
            {
                return Resultado.Error(resultado.Errors.Select(e => e.Description));
            }

            return Resultado.Ok();
        }

        public async Task<UsuarioDto?> ObtenerPerfilAsync(string userId)
        {
            var usuario = await _userManager.FindByIdAsync(userId);
            if (usuario == null)
            {
                return null;
            }

            var roles = await _userManager.GetRolesAsync(usuario);

            return new UsuarioDto
            {
                Id = usuario.Id,
                Nombre = usuario.Nombre,
                Email = usuario.Email ?? "",
                Rol = roles.FirstOrDefault() ?? "",
                Habilitado = usuario.Habilitado
            };
        }

        public async Task<Resultado> CambiarContrasenaAsync(string userId, string passwordActual, string passwordNueva)
        {
            var usuario = await _userManager.FindByIdAsync(userId);
            if (usuario == null)
            {
                return Resultado.Error("Usuario no encontrado.");
            }

            // ChangePasswordAsync verifica que la contraseña actual sea correcta
            var resultado = await _userManager.ChangePasswordAsync(usuario, passwordActual, passwordNueva);
            if (!resultado.Succeeded)
            {
                return Resultado.Error(resultado.Errors.Select(e => e.Description));
            }

            // Al cambiar la contraseña cambia el SecurityStamp, renovamos la cookie para no cerrar la sesion
            await _signInManager.RefreshSignInAsync(usuario);
            return Resultado.Ok();
        }
    }
}
