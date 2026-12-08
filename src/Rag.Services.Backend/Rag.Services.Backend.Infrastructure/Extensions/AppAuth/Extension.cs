using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Rag.Services.Backend.Infrastructure.Extensions.AppAuth
{
    public static class Extension
    {
        public static IServiceCollection AddAppAuthorization(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddAuthentication(AuthSchemes.Bearer)
                .AddPolicyScheme(
                    AuthSchemes.Bearer,
                    AuthSchemes.Bearer,
                    o => o.ForwardDefaultSelector = context => SelectScheme(context, configuration));

            services.AddAuthorizationBuilder()
                .SetDefaultPolicy(new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .AddAuthenticationSchemes(AuthSchemes.Bearer)
                    .Build());

            return services;
        }

        // Routes the request to the JWT scheme that matches the token issuer (Keycloak or Google)
        private static string SelectScheme(HttpContext context, IConfiguration configuration)
        {
            var authorization = context.Request.Headers.Authorization.ToString();
            const string prefix = "Bearer ";

            if (authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                var handler = new JwtSecurityTokenHandler();
                var token = authorization[prefix.Length..];

                if (handler.CanReadToken(token) && handler.ReadJwtToken(token).Issuer == configuration["Keycloak:AuthorityUrl"])
                {
                    return AuthSchemes.Keycloak;
                }
            }

            return AuthSchemes.Google;
        }
    }
}
