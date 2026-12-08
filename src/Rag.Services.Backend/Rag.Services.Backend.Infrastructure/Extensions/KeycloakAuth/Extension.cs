using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Rag.Services.Backend.Domain.Models;
using Rag.Services.Backend.Infrastructure.Extensions.AppAuth;
using Rag.Services.Backend.Infrastructure.Extensions.EfCore;

namespace Rag.Services.Backend.Infrastructure.Extensions.KeycloakAuth
{
    public static class Extension
    {
        public static IServiceCollection AddKeycloakAuthorization(this IServiceCollection services, IConfiguration configuration)
        {
            var allowedClientIds = configuration.GetSection("Keycloak:ClientIds").Get<string[]>() ?? [];

            services.AddAuthentication()
                .AddJwtBearer(
                    AuthSchemes.Keycloak,
                    o =>
                    {
                        o.RequireHttpsMetadata = false;
                        o.Authority = configuration["Keycloak:AuthorityUrl"];
                        o.TokenValidationParameters = new TokenValidationParameters()
                        {
                            ValidateAudience = false,
                            ValidateIssuerSigningKey = true,
                            ValidateIssuer = true,
                            ValidIssuer = configuration["Keycloak:AuthorityUrl"],
                            ValidateLifetime = true,
                            ClockSkew = TimeSpan.Zero,
                        };

                        o.Events = new JwtBearerEvents
                        {
                            OnTokenValidated = async context =>
                            {
                                var principal = context.Principal;

                                // Accept only tokens issued to the known rag-local clients (access tokens carry aud=account by default)
                                var azp = principal?.FindFirst("azp")?.Value;
                                if (principal is null || azp is null || !allowedClientIds.Contains(azp))
                                {
                                    context.Fail("Token was not issued for this client");
                                    return;
                                }

                                var keycloakId = principal.FindFirst("sub")?.Value ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                                // Service account tokens (client credentials) carry no email, so preferred_username is used instead
                                var email = principal.FindFirst("email")?.Value ?? principal.FindFirst(ClaimTypes.Email)?.Value
                                    ?? principal.FindFirst("preferred_username")?.Value;
                                var name = principal.FindFirst("name")?.Value ?? principal.FindFirst(ClaimTypes.Name)?.Value;

                                if (string.IsNullOrEmpty(keycloakId) || string.IsNullOrEmpty(email))
                                {
                                    context.Fail("Invalid token claims");
                                    return;
                                }

                                var dbContext = context.HttpContext.RequestServices.GetRequiredService<DataContext>();
                                var user = await dbContext.Users.FirstOrDefaultAsync(u => u.KeycloakId == keycloakId);

                                if (user == null)
                                {
                                    user = new User
                                    {
                                        KeycloakId = keycloakId,
                                        Email = email,
                                        Name = name ?? email,
                                        CreatedAt = DateTime.UtcNow,
                                        LastLoginAt = DateTime.UtcNow
                                    };
                                    dbContext.Users.Add(user);
                                }
                                else
                                {
                                    user.LastLoginAt = DateTime.UtcNow;
                                    user.Name = name ?? user.Name;
                                }

                                await dbContext.SaveChangesAsync();

                                principal.AddIdentity(new ClaimsIdentity(new[] { new Claim("user_id", user.Id.ToString()) }));
                            }
                        };
                    });

            return services;
        }
    }
}