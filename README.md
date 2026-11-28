# Módulo de autenticación segura - Taller Automotriz (AA01)

Módulo de identidad para el sistema web de un taller mecánico: registro, inicio y cierre de sesión, recuperación de contraseña por correo real, perfil y administración de usuarios con roles **Cliente** y **Administrador**.

Programación Web I - Actividad Autónoma 1.

## Tecnologías

- ASP.NET Core MVC (.NET 10)
- SQL Server (LocalDB) + Entity Framework Core 10
- ASP.NET Core Identity (usuarios, roles, hash PBKDF2, tokens, bloqueo)
- SMTP con `System.Net.Mail` para el envío de correos (Gmail)
- Bootstrap 5 para las vistas

## Funcionalidades

| Funcionalidad | Descripción |
|---|---|
| Registro | Nombre, correo y contraseña con confirmación. Correo único. Todo usuario nuevo recibe el rol **Cliente** |
| Inicio y cierre de sesión | Login con correo y contraseña, mensajes genéricos, opción «Recordarme» y logout |
| Bloqueo temporal | 5 intentos fallidos bloquean la cuenta 5 minutos |
| Recuperación de contraseña | Envía un enlace real al correo con un token que vence en 5 minutos y solo se puede usar una vez |
| Perfil | Ver los datos propios y cambiar la contraseña indicando la actual |
| Administración | Listar usuarios, cambiar rol, habilitar o deshabilitar cuentas y desbloquear cuentas bloqueadas por intentos fallidos |
| Protección del último admin | No se puede deshabilitar ni quitar el rol al último administrador activo |
| Acceso denegado | Página que se muestra cuando un usuario sin permisos intenta entrar a una ruta protegida |

## Arquitectura (3 capas)

```
Login/
├── ScriptBD.sql           -> Script SQL para crear la base de datos
├── README.md
└── ModuloLogin/
    ├── Controllers/       -> Presentación: reciben los formularios y llaman a los servicios
    ├── Views/             -> Presentación: vistas Razor
    ├── Models/            -> ViewModels con validaciones ([Required], [EmailAddress], [Compare])
    ├── Negocio/           -> Reglas: AuthService, UsuarioService, IEmailService
    ├── Datos/             -> AppDbContext, ApplicationUser, DbSeeder (roles y admin inicial)
    ├── Infraestructura/   -> SmtpEmailService (implementa IEmailService)
    ├── Migrations/        -> Migraciones de EF Core
    └── Program.cs         -> Configuración de Identity, cookies, seguridad y servicios
```

Los controladores no usan `UserManager` ni el `DbContext` directamente; todo pasa por los servicios de `Negocio/`.

## Requisitos

- .NET SDK 10
- SQL Server LocalDB (viene con Visual Studio)
- Herramienta EF: `dotnet tool install --global dotnet-ef`
- Una cuenta de Gmail con contraseña de aplicación (o cualquier otro servidor SMTP)

## Cómo ejecutar

### 1. Clonar y entrar a la carpeta del proyecto
```
cd Login/ModuloLogin
```

### 2. Configurar el correo (Gmail)
1. Activar la **verificación en 2 pasos** en la cuenta de Google.
2. Crear una **contraseña de aplicación** en https://myaccount.google.com/apppasswords
3. Copiar la clave de 16 letras **sin espacios**.

### 3. Configurar los secretos con User Secrets
Los secretos **no se guardan en el repositorio**. Se pueden configurar con comandos:
```
dotnet user-secrets set "Smtp:User" "<correo de gmail>"
dotnet user-secrets set "Smtp:Pass" "<contraseña de aplicación>"
dotnet user-secrets set "Admin:Password" "<contraseña del admin inicial>"
```
O en Visual Studio: clic derecho en el proyecto → **Administrar secretos de usuario**:
```json
{
  "Smtp": {
    "User": "<correo de gmail>",
    "Pass": "<contraseña de aplicación>"
  },
  "Admin": {
    "Password": "<contraseña del admin inicial>"
  }
}
```
Opcionales: `Smtp:Host` (por defecto `smtp.gmail.com`), `Smtp:Port` (`587`) y `Smtp:From` (por defecto el mismo `Smtp:User`).

### 4. Crear la base de datos
La base se crea sola al iniciar la aplicación. También se puede crear con:
```
dotnet ef database update
```
O ejecutando el script `ScriptBD.sql` en SQL Server.

### 5. Ejecutar
```
dotnet run --launch-profile https
```
Abrir https://localhost:7099

Usar siempre el perfil **https**, porque la cookie de autenticación está configurada como `Secure` y solo se envía por HTTPS.

Al iniciar, `DbSeeder` crea los roles **Cliente** y **Administrador** y el administrador inicial con el correo de `Admin:Email` (appsettings.json) y la contraseña de `Admin:Password` (User Secrets).

## Usuarios de prueba (ficticios)

| Correo | Contraseña | Rol |
|---|---|---|
| admin@taller.test | la que se configure en `Admin:Password` | Administrador |
| cliente1@taller.test | Cliente2026 | Cliente (se crea desde el formulario de registro) |

Para probar la recuperación de contraseña hay que registrarse con un **correo real**, porque los correos `@taller.test` no existen.

## Configuración de seguridad

| Requisito | Cómo se hizo |
|---|---|
| Hash de contraseñas | `PasswordHasher` de Identity (PBKDF2 con sal e iteraciones) |
| Política de contraseña | Mínimo 8 caracteres, mayúscula, minúscula y número |
| Correo único | `options.User.RequireUniqueEmail = true` |
| Bloqueo por intentos | 5 intentos fallidos = 5 minutos bloqueado (el admin puede desbloquear antes) |
| Mensajes genéricos | "Correo o contraseña incorrectos" sin decir cuál falló |
| Recuperación | Siempre muestra el mismo mensaje, exista o no el correo |
| Token de recuperación | Vence en 5 minutos y se invalida al usarse (cambia el SecurityStamp) |
| Cookie | `HttpOnly`, `Secure` (solo HTTPS), `SameSite=Lax` |
| Antiforgery | Filtro global `AutoValidateAntiforgeryTokenAttribute` en todos los POST |
| Control de acceso | `[Authorize]` en Perfil y `[Authorize(Roles = "Administrador")]` en Admin |
| Último administrador | No se puede deshabilitar ni quitar el rol al último admin activo |
| Secretos | User Secrets, nunca en appsettings ni en GitHub |

### Cookie de sesión vs cookie persistente

- **Sin "Recordarme"**: cookie de sesión (sin fecha de expiración). Se borra al cerrar el navegador, aunque algunos navegadores la conservan si tienen activada la opción de restaurar pestañas.
- **Con "Recordarme"**: cookie persistente que dura **7 días** (`ExpireTimeSpan`), con expiración deslizante.
- En ambos casos la sesión se mantiene al recargar y en otras pestañas del mismo perfil del navegador. La ventana de incógnito tiene sus propias cookies, por eso pide iniciar sesión otra vez.
- Al cerrar sesión se elimina la cookie y ya no se puede entrar a las páginas protegidas.

## Desarrollo local vs despliegue público

El enlace de recuperación se arma con la dirección desde donde se hizo la solicitud. En local es `https://localhost:7099/...`, y ese enlace **solo funciona en la computadora donde corre la aplicación**. En un despliegue público el enlace tendría el dominio real del servidor, y los secretos se configurarían como variables de entorno del servidor.

## Verificar el envío de correos

En la consola (o en la ventana **Salida** de Visual Studio) aparece:

- `Correo de recuperacion enviado al usuario ...` → el correo se envió.
- `Error al enviar el correo de recuperacion` → falló, con el motivo (por ejemplo, clave de aplicación incorrecta).
- Ninguna de las dos → el correo escrito no está registrado o la cuenta está deshabilitada (por seguridad no se avisa en pantalla).

## Casos de prueba

| N.º | Prueba | Resultado |
|---|---|---|
| 1 | Registrar Cliente válido | Usuario creado con rol Cliente |
| 2 | Correo duplicado o contraseña inválida | Registro rechazado |
| 3 | Login válido y logout | Entra al perfil; después del logout redirige al login |
| 4 | Contraseña incorrecta repetida | Error genérico y bloqueo de 5 minutos |
| 5 | Solicitar recuperación | Llega el correo con el enlace |
| 6 | Restablecer con token válido | Se cambia la contraseña y se puede iniciar sesión |
| 7 | Token inválido, vencido o reutilizado | Rechazado |
| 8 | Cliente entra a /Admin | Acceso denegado |
| 9 | Admin cambia rol o estado | Se actualiza y se aplica |
| 10 | Cliente intenta asignarse Administrador | Acceso denegado |
| 11 | Cambio con contraseña actual errónea | No se modifica |
| 12 | Recargar y abrir otra pestaña | Sigue autenticado |
| 13 | Ventana de incógnito | Pide iniciar sesión |
| 14 | "Recordarme" y cerrar sesión | Cookie de 7 días; logout impide el acceso |
