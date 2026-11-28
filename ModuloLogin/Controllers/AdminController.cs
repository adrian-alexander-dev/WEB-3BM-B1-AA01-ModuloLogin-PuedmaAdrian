using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ModuloLogin.Negocio;

namespace ModuloLogin.Controllers
{
    // Solo el rol Administrador puede entrar. Si un Cliente escribe la URL a mano
    // el servidor lo manda a Acceso denegado (no basta con ocultar el menu)
    [Authorize(Roles = "Administrador")]
    public class AdminController : Controller
    {
        private readonly IUsuarioService _usuarioService;

        public AdminController(IUsuarioService usuarioService)
        {
            _usuarioService = usuarioService;
        }

        public async Task<IActionResult> Index()
        {
            var usuarios = await _usuarioService.ListarUsuariosAsync();
            return View(usuarios);
        }

        [HttpPost]
        public async Task<IActionResult> CambiarRol(string id, string rol)
        {
            var resultado = await _usuarioService.CambiarRolAsync(id, rol);
            MostrarResultado(resultado, "Rol actualizado correctamente.");
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> CambiarEstado(string id, bool habilitar)
        {
            var resultado = await _usuarioService.CambiarEstadoAsync(id, habilitar);
            MostrarResultado(resultado, habilitar ? "Cuenta habilitada." : "Cuenta deshabilitada.");
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Desbloquear(string id)
        {
            var resultado = await _usuarioService.DesbloquearAsync(id);
            MostrarResultado(resultado, "Cuenta desbloqueada.");
            return RedirectToAction("Index");
        }

        private void MostrarResultado(Resultado resultado, string mensajeExito)
        {
            if (resultado.Exito)
            {
                TempData["Mensaje"] = mensajeExito;
            }
            else
            {
                TempData["Error"] = string.Join(" ", resultado.Errores);
            }
        }
    }
}
