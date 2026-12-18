using System.Security.Claims;
using GestionProduits.Api.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace GestionProduits.Api.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddKeycloakAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        var keycloak = configuration.GetSection("Keycloak");

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = keycloak["Authority"];
                options.Audience = keycloak["Audience"];
                options.RequireHttpsMetadata = keycloak.GetValue("RequireHttpsMetadata", true);
                options.MapInboundClaims = false;   // garde les noms bruts : sub, preferred_username...

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    NameClaimType = "preferred_username",
                    RoleClaimType = ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents
                {
                    // Jeton présent mais invalide (expiré, mauvaise audience, signature...)
                    OnAuthenticationFailed = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>().CreateLogger("Auth.Jwt");
                        logger.LogWarning("Jeton rejeté pour {Path} : {Reason}",
                            context.Request.Path, context.Exception.Message);
                        return Task.CompletedTask;
                    },

                    // Jeton valide : on convertit les rôles Keycloak en rôles .NET
                    OnTokenValidated = context =>
                    {
                        if (context.Principal?.Identity is ClaimsIdentity identity)
                            KeycloakRoleMapper.MapRealmRoles(identity);
                        return Task.CompletedTask;
                    },

                    // Jeton valide mais rôle insuffisant (403)
                    OnForbidden = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>().CreateLogger("Auth.Jwt");
                        logger.LogWarning("Accès refusé à {Path} pour {UserName}",
                            context.Request.Path, context.Principal?.Identity?.Name);
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.AdminOnly, policy => policy.RequireRole("admin"))
            .AddPolicy(Policies.UserOrAdmin, policy => policy.RequireRole("user", "admin"));

        return services;
    }
}