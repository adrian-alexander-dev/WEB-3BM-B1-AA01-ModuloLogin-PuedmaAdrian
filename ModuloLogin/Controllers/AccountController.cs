using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ModuloLogin.Models;
using ModuloLogin.Negocio;

namespace ModuloLogin.Controllers
{
    // Registro, login, logout y recuperacion de contraseña.
    // El controlador solo recibe los formularios y llama al servicio, las reglas estan en Negocio/AuthService
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;

        public AccountController(IAuthService authService)
        {
            _authService = authService;
        }

        // ---------------- REGISTRO ----------------

        [HttpGet]
        public IActionResult Registro()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Perfil");
            }
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Registro(RegistroViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var resultado = await _authService.RegistrarAsync(modelo.Nombre.Trim(), modelo.Email.Trim(), modelo.Password);
            if (!resultado.Exito)
            {
                AgregarErrores(resultado);
                return View(modelo);
            }

            TempData["Mensaje"] = "Cuenta creada correctamente. Ya puedes iniciar sesión.";
            return RedirectToAction("Login");
        }

        // ---------------- LOGIN ----------------

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Perfil");
            }
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel modelo, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var resultado = await _authService.IniciarSesionAsync(modelo.Email.Trim(), modelo.Password, modelo.Recordarme);
            if (!resultado.Exito)
            {
                AgregarErrores(resultado);
                return View(modelo);
            }

            // Url.IsLocalUrl evita que nos redirijan a otra pagina externa (open redirect)
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Perfil");
        }

        // ---------------- LOGOUT ----------------

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _authService.CerrarSesionAsync();
            return RedirectToAction("Login");
        }

        // ---------------- OLVIDE MI CONTRASEÑA ----------------

        [HttpGet]
        public IActionResult OlvideContrasena()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> OlvideContrasena(OlvideContrasenaViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            // Direccion completa de la pagina Restablecer (ej: https://localhost:7099/Account/Restablecer)
            string urlRestablecer = Url.Action("Restablecer", "Account", null, Request.Scheme)!;

            await _authService.SolicitarRecuperacionAsync(modelo.Email.Trim(), urlRestablecer);

            // Siempre mostramos el mismo mensaje, exista o no el correo
            return RedirectToAction("OlvideContrasenaConfirmacion");
        }

        [HttpGet]
        public IActionResult OlvideContrasenaConfirmacion()
        {
            return View();
        }

        // ---------------- RESTABLECER CONTRASEÑA ----------------

        [HttpGet]
        public IActionResult Restablecer(string? userId, string? token)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
            {
                TempData["Error"] = "El enlace no es valido.";
                return RedirectToAction("Login");
            }

            var modelo = new RestablecerViewModel { UserId = userId, Token = token };
            return View(modelo);
        }

        [HttpPost]
        public async Task<IActionResult> Restablecer(RestablecerViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var resultado = await _authService.RestablecerContrasenaAsync(modelo.UserId, modelo.Token, modelo.Password);
            if (!resultado.Exito)
            {
                AgregarErrores(resultado);
                return View(modelo);
            }

            TempData["Mensaje"] = "Tu contraseña fue cambiada. Ya puedes iniciar sesión con la nueva contraseña.";
            return RedirectToAction("Login");
        }

        // ---------------- ACCESO DENEGADO ----------------

        [HttpGet]
        public IActionResult AccesoDenegado()
        {
            Response.StatusCode = 403;
            return View();
        }

        private void AgregarErrores(Resultado resultado)
        {
            foreach (var error in resultado.Errores)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }
    }
}
