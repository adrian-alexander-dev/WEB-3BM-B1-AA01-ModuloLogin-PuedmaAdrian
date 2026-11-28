using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ModuloLogin.Datos;
using ModuloLogin.Infraestructura;
using ModuloLogin.Negocio;

var builder = WebApplication.CreateBuilder(args);

// ---------- Capa de datos: SQL Server con Entity Framework ----------
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---------- ASP.NET Core Identity ----------
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Politica de contraseña
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;

    // Correo unico
    options.User.RequireUniqueEmail = true;

    // Bloqueo temporal: 5 intentos fallidos = 5 minutos bloqueado
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders()
.AddErrorDescriber<ErroresIdentityEspanol>();

// El token para recuperar la contraseña vence en 5 minutos
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromMinutes(5);
});

// Cada minuto se revisa si el usuario cambio (rol, cuenta deshabilitada, etc.)
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(1);
});

// ---------- Cookie de autenticacion ----------
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccesoDenegado";

    options.Cookie.Name = "TallerAuth";
    options.Cookie.HttpOnly = true;                           // JavaScript no puede leer la cookie
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;  // solo se envia por HTTPS
    options.Cookie.SameSite = SameSiteMode.Lax;               // Lax para que funcione el enlace del correo

    // Si marca "Recordarme" la cookie dura 7 dias. Si no, es cookie de sesion.
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});

// ---------- MVC con antiforgery en todos los POST ----------
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// ---------- Servicios de la capa de negocio e infraestructura ----------
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IEmailService, SmtpEmailService>();

var app = builder.Build();

// Crear la base, los roles y el admin inicial
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await DbSeeder.InicializarAsync(scope.ServiceProvider, app.Configuration, logger);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // primero autenticacion (quien es)
app.UseAuthorization();  // despues autorizacion (que puede hacer)

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
