using Microsoft.IdentityModel.Tokens;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Services;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using PCP_Shooting.Security;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddAzureWebAppDiagnostics();

builder.Services.AddPersistence(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("Postgres");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("Configure ConnectionStrings:Postgres before using persistence.");
    }

    options.UseNpgsql(connectionString);
});

// Add services to the container.

builder.Services.AddScoped<IPedidosService, PedidosService>();
builder.Services.AddScoped<IMembresiasService, MembresiasService>();
builder.Services.AddScoped<IContratacionCartaqService,ContratacionCartaqService>();
builder.Services.AddScoped<OperacionCartaqService>();
builder.Services.AddScoped<HistorialCartaqService>();
builder.Services.AddScoped<EquipoCartaqService>();
builder.Services.AddScoped<LiberacionesReservaService>();
builder.Services.AddScoped<InscripcionesEventosService>();
builder.Services.AddScoped<IInscripcionesEventosService>(sp=>sp.GetRequiredService<InscripcionesEventosService>());
builder.Services.AddOptions<PCP_Shooting.Domain.Models.ContratacionCartaqOptions>().BindConfiguration("Cartaq");
builder.Services.AddScoped<IUsuariosService, UsuariosService>();
builder.Services.AddScoped<IFidelidadService,FidelidadService>();
builder.Services.AddScoped<ISellosPaquetesService, SellosPaquetesService>();
builder.Services.AddScoped<IPremiosPaquetesService, PremiosPaquetesService>();
builder.Services.AddScoped<ConfiguracionPremiosService>();
builder.Services.AddScoped<ReservasWebService>();
builder.Services.AddOptions<PCP_Shooting.Domain.Models.SellosPaquetesOptions>().BindConfiguration("FidelidadPaquetes")
    .Validate(o => !o.Habilitado || o.ModoPaquetes, "Selecciona ModoPaquetes antes de habilitar acreditaciones.")
    .Validate(o => !(o.PremiosHabilitados || o.CanjesHabilitados) || o.ModoPaquetes, "Premios y canjes requieren ModoPaquetes.")
    .Validate(o => !o.PremiosHabilitados || o.PaquetePremioId.HasValue && o.PaquetePremioId != Guid.Empty, "Selecciona el paquete básico 30 para generar premios.")
    .Validate(o => !o.Habilitado || o.InicioUtc.HasValue, "Configura InicioUtc antes de habilitar sellos por paquetes.").ValidateOnStart();
builder.Services.AddScoped<ILlegadasService,LlegadasService>();
builder.Services.Configure<PCP_Shooting.Domain.Models.ResponsivasOptions>(builder.Configuration.GetSection("Responsivas"));
builder.Services.AddScoped<ResponsivasService>();
builder.Services.AddScoped<IResponsivasReserva>(sp=>sp.GetRequiredService<ResponsivasService>());
builder.Services.AddScoped<IProductosService, ProductosService>();
builder.Services.AddScoped<IOpcionesProductoService,OpcionesProductoService>();
builder.Services.AddScoped<IImportacionProductosService,ImportacionProductosService>();
builder.Services.AddScoped<IAlimentosService, AlimentosService>();
builder.Services.AddScoped<IOrdenesAlimentosService, OrdenesAlimentosService>();
builder.Services.AddOptions<PCP_Shooting.Domain.Models.OrdenesAlimentosOptions>().BindConfiguration("Alimentos").ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddScoped<IInventarioService, InventarioService>();
builder.Services.AddScoped<IPerfilesService, PerfilesService>();
builder.Services.AddScoped<IClientesPersonasService,ClientesPersonasService>();
builder.Services.AddScoped<IBeneficiariosReservaService, BeneficiariosReservaService>();
builder.Services.AddSingleton<IMatriculasClientes,MatriculasClientes>();
builder.Services.AddScoped<IAuthorizationHandler, AccesoPerfilHandler>();
builder.Services.AddScoped<AccesoAlimentosFilter>();
builder.Services.AddScoped<ISupabaseUsuariosPersistence, SupabaseUsuariosPersistence>();
builder.Services.AddScoped<IAdministradorInicialService, AdministradorInicialService>();
builder.Services.AddScoped<IEscriturasService, EscriturasService>();
builder.Services.AddScoped<IImagenesService, ImagenesService>();
builder.Services.AddHttpClient<IImagenStorage, SupabaseImagenStorage>();
builder.Services.AddHttpClient<IEliminacionImagenStorage, SupabaseImagenStorage>();
builder.Services.AddScoped<IEliminacionProductosService, EliminacionProductosService>();
builder.Services.AddHttpClient("MercadoPago", client => client.BaseAddress = new Uri("https://api.mercadopago.com/"));
builder.Services.Configure<MercadoPagoOptions>(builder.Configuration.GetSection(MercadoPagoOptions.Section));
builder.Services.AddScoped<IMercadoPagoService, MercadoPagoService>();
// Sección nueva completa; si no existe, conservar configuración Sandbox previamente desplegada.
builder.Services.Configure<ClipSandboxOptions>(builder.Configuration.GetSection(builder.Configuration.GetSection("Clip").Exists() ? "Clip" : "ClipSandbox"));
builder.Services.AddScoped<ClipSandboxService>();
builder.Services.AddScoped<ClipCheckoutService>();
builder.Services.AddScoped<VencimientosAlimentos>();
builder.Services.AddHostedService<VencimientosAlimentosWorker>();
builder.Services.AddScoped<ClipWebhookService>();
builder.Services.AddHostedService<ClipWebhookWorker>();
builder.Services.AddHostedService<ClipConciliacionWorker>();
builder.Services.Configure<CorreoReservaOptions>(builder.Configuration.GetSection("CorreoReservas"));
builder.Services.AddHttpClient(nameof(CorreoReservaService)).ConfigurePrimaryHttpMessageHandler(() =>
    new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<CorreoReservaService>();
builder.Services.AddHostedService<CorreoReservaWorker>();
builder.Services.AddHttpClient("ClipSandbox", client => { client.Timeout = TimeSpan.FromSeconds(20); client.MaxResponseContentBufferSize = 65536; })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
builder.Services.AddOptions<ConciliacionProgramadaOptions>().Bind(builder.Configuration.GetSection(ConciliacionProgramadaOptions.Section))
    .ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddScoped<IConciliacionProgramadaService,ConciliacionProgramadaService>();
builder.Services.AddHostedService<ConciliacionProgramadaWorker>();
builder.Services.AddScoped<ITransaccionesPersistence, TransaccionesPersistence>();
builder.Services.AddExceptionHandler<OperacionExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.IncludeErrorDetails = false;
    options.TokenValidationParameters.RequireSignedTokens = true;
    options.TokenValidationParameters.RequireExpirationTime = true;
    options.TokenValidationParameters.ValidAlgorithms = new[] { SecurityAlgorithms.EcdsaSha256, SecurityAlgorithms.RsaSha256 };
    options.TokenValidationParameters.ClockSkew = TimeSpan.FromSeconds(30);
    options.TokenValidationParameters.ValidateIssuer = true;
    options.TokenValidationParameters.ValidateAudience = true;
    options.TokenValidationParameters.ValidAudience = "authenticated";
    options.TokenValidationParameters.ValidateLifetime = true;
    options.TokenValidationParameters.ValidateIssuerSigningKey = true;
    options.TokenValidationParameters.RoleClaimType = "pcp_role";

    var projectUrl = builder.Configuration["Supabase:Url"];
    if (!string.IsNullOrWhiteSpace(projectUrl))
    {
        var issuer = projectUrl.TrimEnd('/') + "/auth/v1";
        options.TokenValidationParameters.ValidIssuer = issuer;
        options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
            issuer + "/.well-known/jwks.json", new SupabaseJwksRetriever(issuer));
    }

    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            if (!Guid.TryParse(context.Principal?.FindFirstValue("sub"), out var id) || id == Guid.Empty)
            {
                context.Fail("El token requiere un identificador de usuario válido.");
                return;
            }
            var identity = (ClaimsIdentity)context.Principal!.Identity!;
            foreach (var claim in identity.FindAll("pcp_role").ToArray()) identity.RemoveClaim(claim);

            var db = context.HttpContext.RequestServices.GetRequiredService<PcpShootingDbContext>();
            var perfil = await db.PerfilesUsuario.AsNoTracking()
                .SingleOrDefaultAsync(p => p.Id == id, context.HttpContext.RequestAborted);
            if (perfil?.Activo == true)
                identity.AddClaim(new Claim("pcp_role", perfil.Rol.ToString()));
        }
    };
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("PerfilActivo", policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new AccesoPerfilRequirement()));
    options.AddPolicy("Administrador", policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new AccesoPerfilRequirement(RolUsuario.Administrador)));
    options.AddPolicy("OperacionAlimentos", policy => policy.RequireAuthenticatedUser()
        .AddRequirements(new AccesoPerfilRequirement(RolUsuario.Administrador,RolUsuario.Recepcion,RolUsuario.Barra)));
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAdministracionService, AdministracionService>();
builder.Services.AddScoped<IReportesService, ReportesService>();
builder.Services.AddScoped<IAvisosService, AvisosService>();
builder.Services.AddScoped<IMarcasService, MarcasService>();
builder.Services.AddScoped<ICategoriasTiendaService, CategoriasTiendaService>();
builder.Services.AddScoped<IPortadasService, PortadasService>();
builder.Services.AddScoped<IAvisosPublicosService, AvisosPublicosService>();
builder.Services.AddScoped<IGaleriaService, GaleriaService>();
builder.Services.AddScoped<IContenidoSitioService, ContenidoSitioService>();
builder.Services.AddScoped<IContactoService, ContactoService>();
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("ClipWebhook", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    options.AddPolicy("Contacto", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "sin-ip",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(5), QueueLimit = 0, AutoReplenishment = true }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, _) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
            context.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(espera.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        await Results.Problem(statusCode: 429, title: "Demasiados envíos. Espera unos minutos antes de reintentar.").ExecuteAsync(context.HttpContext);
    };
});
builder.Services.AddScoped<IGaleriaImagenesService, GaleriaImagenesService>();
builder.Services.AddScoped<IImagenesContenidoService, ImagenesContenidoService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IBlogService, BlogService>();
builder.Services.AddScoped<IEventosService, EventosService>();
builder.Services.AddScoped<IOperacionService, OperacionService>();
builder.Services.AddScoped<IPaquetesService, PaquetesService>();
builder.Services.AddScoped<IDisponibilidadService, DisponibilidadService>();
builder.Services.AddScoped<IApartadosService, ApartadosService>();
builder.Services.AddScoped<IReservasWebService, ReservasWebService>();
builder.Services.AddAuthorization(options => options.AddPolicy("OperacionReservas", policy => policy.RequireAuthenticatedUser()
    .AddRequirements(new AccesoPerfilRequirement(RolUsuario.Administrador, RolUsuario.Recepcion))));
builder.Services.AddAuthorization(options =>
    options.AddPolicy("OperacionPedidos", policy => policy.RequireAuthenticatedUser()
        .AddRequirements(new AccesoPerfilRequirement(RolUsuario.Administrador, RolUsuario.Recepcion))));
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>())
        .AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddOptions<PCP_Shooting.Domain.Services.ReglamentoOpciones>()
    .BindConfiguration("Reservas")
    .Validate(o => o.UrlReglamento is { Length: <= 2048 } && Uri.TryCreate(o.UrlReglamento, UriKind.Absolute, out var url)
        && url.Scheme == Uri.UriSchemeHttps && url.UserInfo.Length == 0 && url.Host.Length > 0,
        "Reservas:UrlReglamento requiere una URL HTTPS sin credenciales.")
    .ValidateOnStart();
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Token de acceso de Supabase Auth."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
        }] = Array.Empty<string>()
    });
});
builder.Services.AddHealthChecks().AddCheck<PostgresHealthCheck>("postgres");

var app = builder.Build();

if (args.Contains("--bootstrap-admin", StringComparer.Ordinal))
{
    await using var scope = app.Services.CreateAsyncScope();
    try
    {
        var inicializador = scope.ServiceProvider.GetRequiredService<IAdministradorInicialService>();
        var id = await inicializador.InicializarAsync(builder.Configuration["bootstrap-admin"] ?? "", CancellationToken.None);
        Console.WriteLine($"Administrador inicial configurado. Id {id}");
    }
    catch (PCP_Shooting.Domain.Models.OperacionException exception)
    {
        Console.Error.WriteLine(exception.Message);
        Environment.ExitCode = 1;
    }
    return;
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("Frontend");
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapHealthChecks("/health/postgres").RequireAuthorization("Administrador");
app.MapControllers();

app.Run();

public partial class Program { }
