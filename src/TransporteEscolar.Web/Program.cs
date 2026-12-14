using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Amazon;
using Amazon.DynamoDBv2;
using Amazon.S3;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Persistence;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Security.FirmaDigital;
using TransporteEscolar.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/Cuenta/Ingresar");
    options.Conventions.AllowAnonymousToPage("/Cuenta/AccesoContribuyente");
    options.Conventions.AllowAnonymousToPage("/Cuenta/ConfigurarInicial");
    options.Conventions.AllowAnonymousToPage("/Cuenta/Denegado");
    options.Conventions.AllowAnonymousToPage("/Verificar");
});
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "Demasiadas solicitudes en poco tiempo. Esperá un minuto e intentá nuevamente.", ct);
    };

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var path = httpContext.Request.Path.Value ?? "/";
        var esAuthPost = HttpMethods.IsPost(httpContext.Request.Method) && (
            path.StartsWith("/Cuenta/Ingresar", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/Cuenta/AccesoContribuyente", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/Cuenta/ConfigurarInicial", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/v1/auth/login", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/v1/auth/otp/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/v1/auth/qr/", StringComparison.OrdinalIgnoreCase));
        var esVerificar = path.StartsWith("/Verificar", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/v1/verificar", StringComparison.OrdinalIgnoreCase);

        if (!esAuthPost && !esVerificar)
        {
            return RateLimitPartition.GetNoLimiter("general");
        }

        var ip = httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown";

        var clave = esAuthPost ? $"auth:{ip}" : $"verif:{ip}";
        var limite = esAuthPost ? 10 : 30;

        return RateLimitPartition.GetFixedWindowLimiter(clave, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limite,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });
});

var jwtService = new JwtTokenService(
    builder.Configuration["JWT_SIGNING_KEY"] ?? string.Empty,
    esDesarrollo: builder.Environment.IsDevelopment());
builder.Services.AddSingleton(jwtService);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "TransporteEscolar.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.LoginPath = "/Cuenta/Ingresar";
        options.AccessDeniedPath = "/Cuenta/Denegado";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    })
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.TokenValidationParameters = jwtService.CrearParametrosValidacion();
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ApiAuth", policy =>
    {
        policy.AddAuthenticationSchemes(
            CookieAuthenticationDefaults.AuthenticationScheme,
            JwtBearerDefaults.AuthenticationScheme);
        policy.RequireAuthenticatedUser();
    });
});
builder.Services.AddHttpClient();

var tablaDynamo = builder.Configuration["DYNAMODB_TABLE"]?.Trim();
var usaDynamo = !string.IsNullOrWhiteSpace(tablaDynamo);
if (usaDynamo)
{
    var awsRegion = builder.Configuration["AWS_REGION"];
    var regionEndpoint = !string.IsNullOrWhiteSpace(awsRegion)
        ? RegionEndpoint.GetBySystemName(awsRegion)
        : RegionEndpoint.USEast2;

    builder.Services.AddSingleton<IAmazonDynamoDB>(_ => new AmazonDynamoDBClient(regionEndpoint));
    builder.Services.AddSingleton<ITransporteDynamoStore>(sp =>
        new DynamoDbStore(sp.GetRequiredService<IAmazonDynamoDB>(), tablaDynamo!));

    builder.Services.AddDataProtection()
        .SetApplicationName("TransporteEscolar");
    builder.Services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(sp =>
        new ConfigureOptions<KeyManagementOptions>(options =>
        {
            options.XmlRepository = new DynamoDbDataProtectionXmlRepository(
                sp.GetRequiredService<ITransporteDynamoStore>());
        }));

    builder.Services.AddSingleton<IHabilitacionesWebService>(sp =>
        new HabilitacionesWebService(sp.GetRequiredService<ITransporteDynamoStore>()));
    builder.Services.AddSingleton<IUsuariosService>(sp =>
        new UsuariosService(sp.GetRequiredService<ITransporteDynamoStore>()));
    builder.Services.AddSingleton<IPadronService>(sp =>
        new PadronService(sp.GetRequiredService<ITransporteDynamoStore>()));
    builder.Services.AddSingleton<IContribuyenteOtpService>(sp =>
        new ContribuyenteOtpService(sp.GetRequiredService<ITransporteDynamoStore>()));
    builder.Services.AddSingleton<INotificacionesPushService>(sp =>
        new NotificacionesPushService(sp.GetRequiredService<ITransporteDynamoStore>()));
}
else
{
    builder.Services.AddSingleton<IHabilitacionesWebService, HabilitacionesWebService>();
    builder.Services.AddSingleton<IUsuariosService, UsuariosService>();
    builder.Services.AddSingleton<IPadronService, PadronService>();
    builder.Services.AddSingleton<IContribuyenteOtpService, ContribuyenteOtpService>();
    builder.Services.AddSingleton<INotificacionesPushService, NotificacionesPushService>();
}

builder.Services.AddSingleton<IQrVerificacionService, QrVerificacionService>();
builder.Services.AddSingleton<INotificacionResolucionService, NotificacionResolucionService>();

var bucketResoluciones = builder.Configuration["RESOLUCIONES_S3_BUCKET"]?.Trim();
if (!string.IsNullOrWhiteSpace(bucketResoluciones))
{
    var awsRegionS3 = builder.Configuration["AWS_REGION"];
    var regionS3 = !string.IsNullOrWhiteSpace(awsRegionS3)
        ? RegionEndpoint.GetBySystemName(awsRegionS3)
        : RegionEndpoint.USEast2;
    builder.Services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(regionS3));
    builder.Services.AddSingleton<IAlmacenamientoResoluciones>(sp =>
        new S3AlmacenamientoResoluciones(sp.GetRequiredService<IAmazonS3>(), bucketResoluciones));
}
else
{
    var carpetaLocal = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "resoluciones");
    builder.Services.AddSingleton<IAlmacenamientoResoluciones>(_ => new LocalAlmacenamientoResoluciones(carpetaLocal));
}

// Firma digital de resoluciones (Ley 25.506): validación de la firma del funcionario en el PDF.
builder.Services.AddSingleton(sp =>
    OpcionesFirmaDigital.DesdeConfiguracion(builder.Configuration, sp.GetService<ILoggerFactory>()?.CreateLogger("FirmaDigital")));
builder.Services.AddSingleton<IVerificadorRevocacion>(sp =>
{
    var opciones = sp.GetRequiredService<OpcionesFirmaDigital>();
    if (!opciones.ConsultarRevocacion) return new VerificadorRevocacionDesactivado();
    var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
    return new VerificadorRevocacionOcsp(http, sp.GetService<ILogger<VerificadorRevocacionOcsp>>());
});
builder.Services.AddSingleton<IValidadorFirmaPdf, ValidadorFirmaPdf>();
builder.Services.AddSingleton<CacheValidacionFirma>();

var app = builder.Build();

app.UseForwardedHeaders();

var publicBaseHost = builder.Configuration["PUBLIC_BASE_HOST"]?.Trim();
if (!string.IsNullOrWhiteSpace(publicBaseHost))
{
    app.Use(async (context, next) =>
    {
        context.Request.Host = new HostString(publicBaseHost);
        context.Request.Scheme = "https";
        await next();
    });
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

var enLambda = !string.IsNullOrWhiteSpace(builder.Configuration["AWS_LAMBDA_FUNCTION_NAME"]);
if (!enLambda)
{
    app.UseHttpsRedirection();
}
var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".geojson"] = "application/geo+json";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypeProvider
});

// Cabeceras de seguridad y CSP estricta con nonce por solicitud (sin unsafe-inline)
app.Use(async (context, next) =>
{
    var nonceBytes = RandomNumberGenerator.GetBytes(16);
    var nonce = Convert.ToBase64String(nonceBytes);
    context.Items["CspNonce"] = nonce;

    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["X-Frame-Options"] = "DENY";
    headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=(self)";
    headers["Content-Security-Policy"] =
        $"default-src 'self'; " +
        $"script-src 'self' 'nonce-{nonce}' https://unpkg.com https://cdn.tailwindcss.com; " +
        $"style-src 'self' 'unsafe-inline' https://cdn.tailwindcss.com https://unpkg.com https://fonts.googleapis.com; " +
        $"img-src 'self' data: https://wms.ign.gob.ar https://tile.openstreetmap.org https://*.tile.openstreetmap.org https://server.arcgisonline.com https://unpkg.com; " +
        $"font-src 'self' https://fonts.gstatic.com; " +
        $"connect-src 'self'; " +
        $"frame-ancestors 'none'; " +
        $"base-uri 'self'; " +
        $"form-action 'self';";

    context.Response.OnStarting(() =>
    {
        if (context.User?.Identity?.IsAuthenticated == true && !headers.ContainsKey("Cache-Control"))
        {
            headers["Cache-Control"] = "no-store, no-cache";
            headers["Pragma"] = "no-cache";
        }
        return Task.CompletedTask;
    });

    await next();
});

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Aislamiento estricto del portal Contribuyente: bloquea cualquier ruta administrativa
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true
        && context.User.IsInRole(RolesSistema.Contribuyente))
    {
        var path = context.Request.Path.Value ?? "/";
        var handler = context.Request.Query["handler"].ToString();
        var esDescargaPdf = HttpMethods.IsGet(context.Request.Method)
            && path.StartsWith("/Habilitaciones/Detalle/", StringComparison.OrdinalIgnoreCase)
            && string.Equals(handler, "DescargarResolucion", StringComparison.OrdinalIgnoreCase);

        var permitida = esDescargaPdf
            || path.StartsWith("/MiHabilitacion", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/Habilitaciones/Constancia", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/Habilitaciones/Credencial", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/Verificar", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/Cuenta/Salir", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/Cuenta/Denegado", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/Cuenta/AccesoContribuyente", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/Cuenta/Ingresar", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/v1/mi-habilitacion", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/api/v1/auth", StringComparison.OrdinalIgnoreCase);

        if (!permitida)
        {
            if (HttpMethods.IsGet(context.Request.Method))
            {
                context.Response.Redirect("/MiHabilitacion");
                return;
            }
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }

    await next();
});

app.MapRazorPages();

// Endpoints mínimos de API
app.MapPost("/api/v1/auth/login", (
    [FromBody] LoginApiRequest request,
    IUsuariosService usuariosService,
    JwtTokenService tokenService) =>
{
    if (request is null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.Unauthorized();
    }

    var usuario = usuariosService.Autenticar(request.Email, request.Password);
    if (usuario is null)
    {
        return Results.Unauthorized();
    }

    var token = tokenService.GenerarToken(
        usuario.Id.ToString(),
        usuario.Nombre,
        usuario.Email,
        usuario.Rol,
        usuario.Partido,
        usuario.CuitCuil);

    return Results.Ok(new
    {
        token,
        usuario = new
        {
            id = usuario.Id,
            nombre = usuario.Nombre,
            email = usuario.Email,
            rol = usuario.Rol,
            partido = usuario.Partido,
            cuitCuil = usuario.CuitCuil
        }
    });
}).AllowAnonymous();

app.MapPost("/api/v1/auth/otp/solicitar", (
    [FromBody] OtpSolicitarApiRequest request,
    IHabilitacionesWebService habilitaciones,
    IContribuyenteOtpService otpService,
    INotificacionResolucionService notificacionService) =>
{
    var entrada = (request?.DniCuit ?? string.Empty).Trim();
    var digitos = new string(entrada.Where(char.IsDigit).ToArray());
    if (digitos.Length < 7)
    {
        return Results.Json(
            new { mensaje = "Ingresá tu DNI o CUIT/CUIL (sin espacios)." },
            statusCode: StatusCodes.Status400BadRequest);
    }

    var expedientes = habilitaciones.ListarPorTitularCuit(entrada);
    var primeroConCorreo = expedientes.FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.CorreoElectronico));
    if (primeroConCorreo is null)
    {
        return Results.Ok(new
        {
            cuitCuil = entrada,
            correoEnmascarado = string.Empty,
            mensaje = "Si el DNI/CUIT tiene una habilitación con correo registrado, te enviamos un código de 6 dígitos."
        });
    }

    if (otpService.EstaEnCooldown(primeroConCorreo.CuitCuil))
    {
        return Results.Json(
            new { mensaje = "Ya enviamos un código recientemente. Esperá 1 minuto antes de pedir otro." },
            statusCode: StatusCodes.Status429TooManyRequests);
    }

    var codigo = otpService.GenerarYGuardar(
        primeroConCorreo.CuitCuil,
        primeroConCorreo.TitularNombre,
        primeroConCorreo.Partido ?? "Lanús");

    var envio = notificacionService.EnviarCodigoAccesoContribuyente(
        primeroConCorreo.CorreoElectronico,
        primeroConCorreo.TitularNombre,
        codigo);

    var correoEnmascarado = otpService.EnmascararCorreo(primeroConCorreo.CorreoElectronico);
    if (!envio.EnviadoPorCorreo)
    {
        return Results.Problem(
            detail: $"No se pudo enviar el código a {correoEnmascarado}: {envio.Mensaje}",
            statusCode: StatusCodes.Status502BadGateway);
    }

    return Results.Ok(new
    {
        cuitCuil = primeroConCorreo.CuitCuil,
        correoEnmascarado,
        mensaje = $"Te enviamos un código de 6 dígitos a {correoEnmascarado}."
    });
}).AllowAnonymous();

app.MapPost("/api/v1/auth/otp/verificar", (
    [FromBody] OtpVerificarApiRequest request,
    IContribuyenteOtpService otpService,
    JwtTokenService tokenService) =>
{
    var entrada = (request?.DniCuit ?? string.Empty).Trim();
    var codigo = (request?.Codigo ?? string.Empty).Trim();
    var (valido, registro, error) = otpService.ValidarYConsumir(entrada, codigo);
    if (!valido || registro is null)
    {
        return Results.BadRequest(new { mensaje = error ?? "Código inválido." });
    }

    var userId = $"contrib-{registro.CuitDigitos}";
    var token = tokenService.GenerarToken(
        userId,
        registro.TitularNombre,
        string.Empty,
        RolesSistema.Contribuyente,
        registro.Partido,
        registro.CuitOriginal);

    return Results.Ok(new
    {
        token,
        usuario = new
        {
            id = userId,
            nombre = registro.TitularNombre,
            email = string.Empty,
            rol = RolesSistema.Contribuyente,
            partido = registro.Partido,
            cuitCuil = registro.CuitOriginal
        }
    });
}).AllowAnonymous();

app.MapPost("/api/v1/auth/qr/iniciar", (
    [FromBody] QrIniciarApiRequest request,
    IHabilitacionesWebService habilitaciones,
    IContribuyenteOtpService otpService,
    INotificacionResolucionService notificacionService) =>
{
    var crudo = (request?.Codigo ?? string.Empty).Trim();
    if (string.IsNullOrWhiteSpace(crudo))
    {
        return Results.BadRequest(new { mensaje = "No se detectó un código QR válido." });
    }

    var codigo = crudo;
    if (Uri.TryCreate(crudo, UriKind.Absolute, out var uri))
    {
        var segmentos = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segmentos.Length > 0)
        {
            codigo = Uri.UnescapeDataString(segmentos[^1]).Trim();
        }
    }
    else if (crudo.Contains('/'))
    {
        var partes = crudo.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length > 0)
        {
            codigo = partes[^1].Trim();
        }
    }

    var hab = habilitaciones.ObtenerPorCodigoVerificacion(codigo);
    if (hab is null || string.IsNullOrWhiteSpace(hab.CorreoElectronico))
    {
        return Results.BadRequest(new
        {
            mensaje = "El código QR no corresponde a una habilitación con correo electrónico registrado."
        });
    }

    if (otpService.EstaEnCooldown(hab.CuitCuil))
    {
        return Results.Json(
            new { mensaje = "Ya enviamos un código recientemente. Esperá 1 minuto antes de pedir otro." },
            statusCode: StatusCodes.Status429TooManyRequests);
    }

    var otp = otpService.GenerarYGuardar(
        hab.CuitCuil,
        hab.TitularNombre,
        hab.Partido ?? "Lanús");

    var envio = notificacionService.EnviarCodigoAccesoContribuyente(
        hab.CorreoElectronico,
        hab.TitularNombre,
        otp);

    var correoEnmascarado = otpService.EnmascararCorreo(hab.CorreoElectronico);
    if (!envio.EnviadoPorCorreo)
    {
        return Results.Problem(
            detail: $"No se pudo enviar el código a {correoEnmascarado}: {envio.Mensaje}",
            statusCode: StatusCodes.Status502BadGateway);
    }

    return Results.Ok(new
    {
        cuitCuil = hab.CuitCuil,
        correoEnmascarado,
        numeroExpediente = hab.NumeroExpediente,
        mensaje = $"QR reconocido ({hab.NumeroExpediente}). Te enviamos un código de 6 dígitos a {correoEnmascarado}."
    });
}).AllowAnonymous();

app.MapGet("/api/v1/mi-habilitacion", (
    ClaimsPrincipal user,
    IHabilitacionesWebService servicio) =>
{
    var ctx = ServicioAutorizacion.ObtenerContexto(user);
    if (ctx.EsContribuyente)
    {
        var cuit = user.ObtenerCuitCuil();
        if (string.IsNullOrWhiteSpace(cuit))
        {
            return Results.Ok(Array.Empty<object>());
        }

        return Results.Ok(servicio.ListarPorTitularCuit(cuit));
    }

    var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(user);
    return Results.Ok(servicio.Listar(partido: partidoEfectivo));
}).RequireAuthorization("ApiAuth");

app.MapGet("/api/v1/habilitaciones", (
    ClaimsPrincipal user,
    IHabilitacionesWebService servicio,
    [FromQuery] string? estado,
    [FromQuery] string? q) =>
{
    EstadoHabilitacion? estadoFiltro = null;
    if (!string.IsNullOrWhiteSpace(estado) &&
        Enum.TryParse<EstadoHabilitacion>(estado, ignoreCase: true, out var parsed))
    {
        estadoFiltro = parsed;
    }

    var ctx = ServicioAutorizacion.ObtenerContexto(user);
    if (ctx.EsContribuyente)
    {
        var cuit = user.ObtenerCuitCuil();
        if (string.IsNullOrWhiteSpace(cuit))
        {
            return Results.Ok(Array.Empty<object>());
        }

        var propios = servicio.Listar(estadoFiltro, q, cuitCuil: cuit);
        return Results.Ok(propios);
    }

    var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(user);
    var items = servicio.Listar(estadoFiltro, q, partido: partidoEfectivo);
    return Results.Ok(items);
}).RequireAuthorization("ApiAuth");

app.MapGet("/api/v1/habilitaciones/{id}", (
    ClaimsPrincipal user,
    IHabilitacionesWebService servicio,
    string id) =>
{
    var item = servicio.ObtenerPorId(id);
    if (item is null)
    {
        return Results.NotFound(new { mensaje = "Habilitación no encontrada." });
    }

    if (!ServicioAutorizacion.PuedeVerHabilitacion(user, item))
    {
        return Results.Forbid();
    }

    return Results.Ok(item);
}).RequireAuthorization("ApiAuth");

app.MapGet("/api/v1/notificaciones", (
    ClaimsPrincipal user,
    INotificacionesPushService notifService) =>
{
    var ctx = ServicioAutorizacion.ObtenerContexto(user);
    if (ctx.EsContribuyente)
    {
        var cuit = user.ObtenerCuitCuil();
        return Results.Ok(notifService.ListarParaContribuyente(cuit, ctx.Partido));
    }

    var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(user);
    return Results.Ok(notifService.ListarTodas(partidoEfectivo));
}).RequireAuthorization("ApiAuth");

app.MapGet("/api/v1/habilitaciones/{id}/resolucion-pdf", (
    ClaimsPrincipal user,
    IHabilitacionesWebService servicio,
    IAlmacenamientoResoluciones almacenamiento,
    string id) =>
{
    var item = servicio.ObtenerPorId(id);
    if (item is null)
    {
        return Results.Json(new { mensaje = "Habilitación no encontrada." }, statusCode: StatusCodes.Status404NotFound);
    }

    if (!ServicioAutorizacion.PuedeVerHabilitacion(user, item))
    {
        return Results.Forbid();
    }

    if (string.IsNullOrWhiteSpace(item.ResolucionPdfClave))
    {
        return Results.Json(new { mensaje = "Esta habilitación todavía no tiene un PDF de resolución adjunto." }, statusCode: StatusCodes.Status404NotFound);
    }

    var bytes = almacenamiento.ObtenerPdf(item.ResolucionPdfClave);
    if (bytes is null || bytes.Length == 0)
    {
        return Results.Json(new { mensaje = "No se pudo recuperar el archivo PDF de la resolución." }, statusCode: StatusCodes.Status404NotFound);
    }

    var nombre = string.IsNullOrWhiteSpace(item.ResolucionPdfNombre)
        ? $"resolucion-{item.Id}.pdf"
        : item.ResolucionPdfNombre;

    return Results.File(bytes, "application/pdf", nombre);
}).RequireAuthorization("ApiAuth");

app.MapGet("/api/v1/habilitaciones/{id}/resolucion-firma", (
    ClaimsPrincipal user,
    IHabilitacionesWebService servicio,
    IAlmacenamientoResoluciones almacenamiento,
    CacheValidacionFirma validacion,
    string id) =>
{
    var item = servicio.ObtenerPorId(id);
    if (item is null)
    {
        return Results.Json(new { mensaje = "Habilitación no encontrada." }, statusCode: StatusCodes.Status404NotFound);
    }

    if (!ServicioAutorizacion.PuedeVerHabilitacion(user, item))
    {
        return Results.Forbid();
    }

    if (string.IsNullOrWhiteSpace(item.ResolucionPdfClave))
    {
        return Results.Json(new { mensaje = "Esta habilitación todavía no tiene un PDF de resolución adjunto." }, statusCode: StatusCodes.Status404NotFound);
    }

    var bytes = almacenamiento.ObtenerPdf(item.ResolucionPdfClave);
    if (bytes is null || bytes.Length == 0)
    {
        return Results.Json(new { mensaje = "No se pudo recuperar el archivo PDF de la resolución." }, statusCode: StatusCodes.Status404NotFound);
    }

    return Results.Ok(RespuestaFirmaResolucion.Desde(validacion.Validar(bytes)));
}).RequireAuthorization("ApiAuth");

app.MapGet("/api/v1/verificar/{codigo}", (
    HttpContext httpContext,
    IHabilitacionesWebService servicio,
    string codigo) =>
{
    var hab = servicio.ObtenerPorCodigoVerificacion(codigo);
    if (hab is null)
    {
        return Results.Json(
            new
            {
                encontrada = false,
                esValida = false,
                mensaje = "No se encontró ninguna habilitación para el código ingresado."
            },
            statusCode: StatusCodes.Status404NotFound);
    }

    var eval = TransporteEscolar.Web.Models.CredencialHabilitacionUi.Evaluar(hab);
    var insignia = TransporteEscolar.Web.Models.EstadoHabilitacionUi.ObtenerInsignia(hab.Estado);
    var esValida = hab.Estado == EstadoHabilitacion.HABILITADA &&
                   (!hab.VencimientoHabilitacion.HasValue || hab.VencimientoHabilitacion.Value >= DateOnly.FromDateTime(DateTime.Today));

    var scheme = string.IsNullOrWhiteSpace(httpContext.Request.Scheme) ? "https" : httpContext.Request.Scheme;
    var host = httpContext.Request.Host.HasValue ? httpContext.Request.Host.Value : "transporte.juliancancelo.com.ar";
    var urlVerificacion = $"{scheme}://{host}/Verificar/{eval.CodigoVerificacion}";

    return Results.Ok(new
    {
        encontrada = true,
        esValida,
        estado = hab.Estado.ToString(),
        estadoTexto = insignia.Texto,
        numeroLicencia = string.IsNullOrWhiteSpace(hab.NumeroLicencia) ? "Sin asignar" : hab.NumeroLicencia,
        numeroExpediente = hab.NumeroExpediente,
        titularPublico = TransporteEscolar.Web.Models.CredencialHabilitacionUi.OcultarTitularParaPublico(hab.TitularNombre, hab.TipoTitular),
        partido = hab.Partido ?? "Lanús",
        vigenciaTexto = hab.VencimientoHabilitacion?.ToString("dd/MM/yyyy") ?? "Sin definir",
        codigoVerificacion = eval.CodigoVerificacion,
        urlVerificacion,
        consultadoEn = DateTimeOffset.UtcNow.ToString("O"),
        unidades = hab.Unidades.Select(u => new
        {
            dominio = u.Dominio,
            marcaModelo = u.MarcaModelo,
            anioFabricacion = u.AnioFabricacion,
            capacidadAsientos = u.CapacidadAsientos,
            apta = u.Apta
        })
    });
}).AllowAnonymous();

app.Run();

internal sealed record LoginApiRequest(string Email, string Password);
internal sealed record OtpSolicitarApiRequest(string DniCuit);
internal sealed record OtpVerificarApiRequest(string DniCuit, string Codigo);
internal sealed record QrIniciarApiRequest(string Codigo);
