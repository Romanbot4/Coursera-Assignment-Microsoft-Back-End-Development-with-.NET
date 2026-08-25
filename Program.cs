using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.OpenApi.Models;
using UserManagementWebApi.Configurations;
using UserManagementWebApi.Middlewares;
using UserManagementWebApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IUserService, InMemoryUserService>();

builder.Services.AddSingleton<ProblemDetailsFactory, ApiProblemDetailsFactory>();

builder.Services.Configure<ApiTokenConfigurations>(
    builder.Configuration.GetSection(ApiTokenConfigurations.SectionName)
);

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddOpenApi(options =>
    options.AddDocumentTransformer<TokenAuthenticationTransformer>()
);

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition(
        TokenAuthenticationTransformer.SchemeName,
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            In = ParameterLocation.Header,
            Description =
                "Paste the API token only. The \"Bearer \" prefix is added automatically.",
        }
    );

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            [
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = TokenAuthenticationTransformer.SchemeName,
                    },
                }
            ] = Array.Empty<string>(),
        }
    );
});

builder.Services.AddControllers();

var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();

app.UseMiddleware<TokenAuthenticationMiddleware>();

app.UseMiddleware<RequestLoggingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();
