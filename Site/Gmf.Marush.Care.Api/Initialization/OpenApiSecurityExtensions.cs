using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Gmf.Marush.Care.Api.Initialization;

internal static class OpenApiSecurityExtensions
{
    private const string Bearer = JwtBearerDefaults.AuthenticationScheme;

    extension(OpenApiOptions options)
    {
        /// <summary>Adds the JWT bearer scheme to the document, so Swagger UI can call the staff endpoints.</summary>
        internal OpenApiOptions SecureWithBearer() =>
            options.AddDocumentTransformer((document, _, _) =>
            {
                _ = document.AddComponent<IOpenApiSecurityScheme>(Bearer, new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = Bearer,
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter 'Bearer <token>' (without quotes)."
                });
                document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(Bearer, document)] = [] }];
                return Task.CompletedTask;
            });
    }
}
