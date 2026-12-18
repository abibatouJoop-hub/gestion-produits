using GestionProduits.Api.Data;
using GestionProduits.Api.Extensions;
using GestionProduits.Api.Middleware;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;
using GestionProduits.Api.Messaging;

// 1) Logger de démarrage : capture les erreurs avant le chargement de la configuration
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Démarrage de GestionProduits.Api");

    var builder = WebApplication.CreateBuilder(args);

    // 2) Logger définitif, piloté par appsettings.json
    builder.Services.AddSerilog((services, lc) => lc
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.AddDbContext<AppDbContext>(opt =>
        opt.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();

    builder.Services.AddKeycloakAuthentication(builder.Configuration);

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddSwaggerGen(c =>
    {
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Collez uniquement l'access_token (sans le mot « Bearer »)."
        });
        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                },
                Array.Empty<string>()
            }
        });
    });

    builder.Services.Configure<KafkaOptions>(builder.Configuration.GetSection("Kafka"));
    builder.Services.AddSingleton<IProduitEventPublisher, KafkaProduitEventPublisher>();
    builder.Services.AddHostedService<ProduitEventsConsumer>();

    builder.Services.AddCors(o => o.AddPolicy("Angular", p =>
        p.WithOrigins("http://localhost:4200")
         .AllowAnyHeader().AllowAnyMethod()
         .WithExposedHeaders(CorrelationIdMiddleware.HeaderName)));

    var app = builder.Build();

    // Ordre du pipeline
    app.UseMiddleware<CorrelationIdMiddleware>();            // 1. CorrelationId
    app.UseSerilogRequestLogging(options =>                  // 2. un log par requête
    {
        options.MessageTemplate =
            "HTTP {RequestMethod} {RequestPath} => {StatusCode} en {Elapsed:0.0000} ms";

        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            var user = httpContext.User;
            diagnosticContext.Set("IsAuthenticated", user.Identity?.IsAuthenticated ?? false);

            if (user.Identity?.IsAuthenticated == true)
            {
                diagnosticContext.Set("UserId", user.FindFirst("sub")?.Value);
                diagnosticContext.Set("UserName", user.Identity.Name);
                diagnosticContext.Set("ClientId", user.FindFirst("azp")?.Value);
            }
        };
    });
    app.UseExceptionHandler();                               // 3. erreurs -> ProblemDetails

    app.UseSwagger();
    app.UseSwaggerUI();

    app.UseHttpsRedirection();
    app.UseCors("Angular");
    app.UseAuthentication();                                 // 4. lit le jeton Keycloak
    app.UseMiddleware<UserLogContextMiddleware>();           // 5. UserId / UserName dans les logs
    app.UseAuthorization();                                  // 6. rôles et politiques

    app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
    app.MapControllers();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "L'application s'est arrêtée de manière inattendue");
}
finally
{
    Log.CloseAndFlush();
}