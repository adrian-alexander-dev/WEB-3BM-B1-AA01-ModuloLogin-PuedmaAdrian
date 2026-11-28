using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ModuloLogin.Models;
using ModuloLogin.Negocio;

namespace ModuloLogin.Controllers
{
    // Area personal: cualquier usuario autenticado (Cliente o Administrador)
    // Cada usuario solo ve y cambia SUS datos, porque el Id sale de la cookie y no de la URL
    [Authorize]
    public class PerfilController : Controller
    {
        private readonly IAuthService _authService;

        public PerfilController(IAuthService authService)
        {
            _authService = authService;
        }

        public async Task<IActionResult> Index()
        {
            var perfil = await _authService.ObtenerPerfilAsync(ObtenerIdUsuario());
            if (perfil == null)
            {
                return RedirectToAction("Login", "Account");
            }
            return View(perfil);
        }

        [HttpGet]
        public IActionResult CambiarContrasena()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CambiarContrasena(CambiarContrasenaViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var resultado = await _authService.CambiarContrasenaAsync(ObtenerIdUsuario(), modelo.PasswordActual, modelo.PasswordNueva);
            if (!resultado.Exito)
            {
                foreach (var error in resultado.Errores)
                {
                    ModelState.AddModelError(string.Empty, error);
                }
                return View(modelo);
            }

            TempData["Mensaje"] = "Contraseña actualizada correctamente.";
            return RedirectToAction("Index");
        }

        private string ObtenerIdUsuario()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        }
    }
}
