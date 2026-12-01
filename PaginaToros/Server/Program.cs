using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PaginaToros.Server.Context;
using PaginaToros.Server.Utilidades;
using System.Text;
using PaginaToros.Server.Repositorio.Contrato;
using PaginaToros.Server.Repositorio.Implementacion;
using Microsoft.Net.Http.Headers;
using Microsoft.Extensions.Options;
using PaginaToros.Server.Services;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
}
var MyCors = "_MyCors";
IConfiguration Configuration = builder.Configuration;

builder.Services.AddCors(options =>
{
    options.AddPolicy(name: MyCors,
        builder =>
        {
            builder.WithOrigins("*");
        }
        );
});
/*AUTORIZACIÓN*/
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Configuration["jwt:key"])),
        ClockSkew = System.TimeSpan.Zero
    });
/*FIN*/
// Add services to the container.

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseMySql(builder.Configuration.GetConnectionString("HerefordConnection"), ServerVersion.Parse("10.3.39-mariadb"), options => options.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: System.TimeSpan.FromSeconds(30),
                    errorNumbersToAdd: null)
                );
});
builder.Services.AddDbContext<hereford_prContext>(options =>
{
    options.UseMySql(builder.Configuration.GetConnectionString("HerefordConnection"), ServerVersion.Parse("10.3.39-mariadb"), options => options.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: System.TimeSpan.FromSeconds(30),
                    errorNumbersToAdd: null)
                );
});
builder.Services.AddAutoMapper(typeof(AutoMapperProfile));
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddHttpClient();
builder.Services.AddScoped<IUserSocioContextService, UserSocioContextService>();
builder.Services.Configure<MailOptions>(builder.Configuration.GetSection(MailOptions.SectionName));
builder.Services.AddSingleton<IMailSender, SmtpMailSender>();
builder.Services.AddScoped<IAccessMailService, AccessMailService>();
builder.Services.AddScoped<IIdentityPasswordService, IdentityPasswordService>();
builder.Services.AddScoped<ICentrosiumRepositorio, CentrosiumRepositorio>();
builder.Services.AddScoped<ICertifsemanRepositorio, CertifsemanRepositorio>();
builder.Services.AddScoped<IDesepla1Repositorio, Desepla1Repositorio>();
builder.Services.AddScoped<IDesepla3Repositorio, Desepla3Repositorio>();
builder.Services.AddScoped<IEstableRepositorio, EstableRepositorio>();
builder.Services.AddScoped<IFutcontrolRepositorio, FutcontrolRepositorio>();
builder.Services.AddScoped<IInspectRepositorio, InspectRepositorio>();
builder.Services.AddScoped<IPlantelRepositorio, PlantelRepositorio>();
builder.Services.AddScoped<IPlantelDiagnosticoRepositorio, PlantelDiagnosticoRepositorio>();
builder.Services.AddScoped<IResin1Repositorio, Resin1Repositorio>();
builder.Services.AddScoped<IResin2Repositorio, Resin2Repositorio>();
builder.Services.AddScoped<IResin3Repositorio, Resin3Repositorio>();
builder.Services.AddScoped<IResin4Repositorio, Resin4Repositorio>();
builder.Services.AddScoped<IResin6Repositorio, Resin6Repositorio>();
builder.Services.AddScoped<IResin8Repositorio, Resin8Repositorio>();
builder.Services.AddScoped<ISocioRepositorio, SocioRepositorio>();
builder.Services.AddScoped<ISolici1Repositorio, Solici1Repositorio>();
builder.Services.AddScoped<ISolici1AuxRepositorio, Solici1AuxRepositorio>();
builder.Services.AddScoped<ITorosRepositorio, TorosRepositorio>();
builder.Services.AddScoped<ITransanRepositorio, TransanRepositorio>();
builder.Services.AddScoped<ITranssbRepositorio, TranssbRepositorio>();
builder.Services.AddHostedService<TransanMailOutboxWorker>();
var app = builder.Build();
var useHttpsFeatures = builder.Configuration.GetValue("Hosting:UseHttps", false);

await EnsureTransferAuditSchemaAsync(app.Services);
await EnsureDeclaracionSchemaAsync(app.Services);
WarnIfMailNotConfigured(app);

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var path = context.Request.Path.Value ?? string.Empty;

        if (path == "/" ||
            path.EndsWith("/index.html", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith("PaginaToros.Client.styles.css", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith("css/app.css", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.Headers[HeaderNames.CacheControl] = "no-cache, no-store, must-revalidate";
            context.Response.Headers[HeaderNames.Pragma] = "no-cache";
            context.Response.Headers[HeaderNames.Expires] = "0";
        }

        return Task.CompletedTask;
    });

    await next();
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error");
    if (useHttpsFeatures)
    {
        app.UseHsts();
    }
}

if (useHttpsFeatures)
{
    app.UseHttpsRedirection();
}

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseCors(MyCors);
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();

// La app arranca igual sin configuración de mail (el resto del sistema no la
// necesita), pero lo dejamos asentado en el log para que no pase inadvertido.
static void WarnIfMailNotConfigured(WebApplication app)
{
    var missing = app.Services.GetRequiredService<IOptions<MailOptions>>().Value.GetMissingSettings();
    if (missing.Count > 0)
    {
        app.Logger.LogWarning(
            "El envío de mails está deshabilitado: falta configurar {Faltantes}. La contraseña se define en la variable de entorno Mail__Password.",
            string.Join(", ", missing));
    }
}

static async Task EnsureTransferAuditSchemaAsync(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<hereford_prContext>();

    const string auditsSql = @"
        ALTER TABLE `TRANSAN_TRANSFER_AUDITS`
            ADD COLUMN IF NOT EXISTS `plantel_origen_codigo` VARCHAR(20) NULL,
            ADD COLUMN IF NOT EXISTS `plantel_destino_codigo` VARCHAR(20) NULL,
            ADD COLUMN IF NOT EXISTS `plantel_origen_anioex` VARCHAR(4) NULL,
            ADD COLUMN IF NOT EXISTS `plantel_destino_anioex` VARCHAR(4) NULL;";

    // La cola de mails se escribe dentro de la misma transacción que la
    // transferencia: si le falta una columna, la transferencia entera se
    // revierte. En producción TRANSAN_MAIL_OUTBOX se creó a mano sin
    // `ultimo_intento` y eso rompió todos los guardados sin dejar rastro
    // visible, así que la aseguramos igual que la tabla de auditoría.
    const string outboxSql = @"
        ALTER TABLE `TRANSAN_MAIL_OUTBOX`
            ADD COLUMN IF NOT EXISTS `ultimo_intento` DATETIME NULL;";

    try
    {
        await db.Database.ExecuteSqlRawAsync(auditsSql);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"No se pudo asegurar el esquema de TRANSAN_TRANSFER_AUDITS: {ex.Message}");
        throw;
    }

    try
    {
        await db.Database.ExecuteSqlRawAsync(outboxSql);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"No se pudo asegurar el esquema de TRANSAN_MAIL_OUTBOX: {ex.Message}");
        throw;
    }
}

static async Task EnsureDeclaracionSchemaAsync(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<hereford_prContext>();

    // Cada línea de inseminación guarda el certificado del que salen sus dosis.
    // Antes solo se guardaba el HBA, y los certificados sin HBA o con el mismo
    // HBA (varias cargas de un toro, "NO INDICA") se confundían entre sí al
    // elegirlos y al descontar o devolver stock. EF lee la columna en toda
    // consulta de DESEPLA3, así que tiene que existir antes de atender pedidos.
    // Ver Server/Sql/20261201_desepla3_certif_id.sql.
    const string desepla3Sql = @"
        ALTER TABLE `DESEPLA3`
            ADD COLUMN IF NOT EXISTS `CERTIF_ID` INT(11) NULL DEFAULT NULL;";

    try
    {
        await db.Database.ExecuteSqlRawAsync(desepla3Sql);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"No se pudo asegurar el esquema de DESEPLA3: {ex.Message}");
        throw;
    }

    // Inspector de cada solicitud de inspección. Antes no se guardaba y la impresión lo
    // deducía de un resultado con el mismo número, que desde que las numeraciones se
    // separaron puede ser de otro establecimiento. EF lee la columna en toda consulta de
    // SOLICI1. Ver Server/Sql/20261201_solici1_icod.sql.
    const string solici1Sql = @"
        ALTER TABLE `SOLICI1`
            ADD COLUMN IF NOT EXISTS `ICOD` VARCHAR(6) NULL DEFAULT NULL;";

    try
    {
        await db.Database.ExecuteSqlRawAsync(solici1Sql);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"No se pudo asegurar el esquema de SOLICI1: {ex.Message}");
        throw;
    }
}
