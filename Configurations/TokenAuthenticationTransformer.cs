using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Models;

namespace UserManagementWebApi.Configurations
{
    public class TokenAuthenticationTransformer : IOpenApiDocumentTransformer
    {
        public const string SchemeName = "Bearer";

        public Task TransformAsync(
            OpenApiDocument document,
            OpenApiDocumentTransformerContext context,
            CancellationToken cancellationToken
        )
        {
            document.Components ??= new OpenApiComponents();

            document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                In = ParameterLocation.Header,
                Description =
                    "Paste the API token only. The \"Bearer \" prefix is added automatically.",
            };

            var requirement = new OpenApiSecurityRequirement
            {
                [
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = SchemeName,
                        },
                    }
                ] = Array.Empty<string>(),
            };

            document.SecurityRequirements.Add(requirement);

            return Task.CompletedTask;
        }
    }
}
