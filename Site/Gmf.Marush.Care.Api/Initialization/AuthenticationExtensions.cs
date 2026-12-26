using System.Text;
using Gmf.Marush.Care.Infrastructure.Injection.Modules;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Gmf.Marush.Care.Api.Initialization;

internal static class AuthenticationExtensions
{
    extension(WebApplicationBuilder builder)
    {
        internal void AddAuthentication()
        {
            var jwtSettings = ConfigurationModule.GetJwtSettings(builder.Configuration);
            _ = builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options => options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidAudience = jwtSettings.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key))
            });
        }
    }
}
