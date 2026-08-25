using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using UserManagementWebApi.Configurations;

namespace UserManagementWebApi.Middlewares
{
    public class TokenAuthenticationMiddleware
    {
        private const string BearerPrefix = "Bearer ";

        private readonly RequestDelegate _next;
        private readonly ILogger<TokenAuthenticationMiddleware> _logger;
        private readonly ApiTokenConfigurations _options;

        public TokenAuthenticationMiddleware(
            RequestDelegate next,
            ILogger<TokenAuthenticationMiddleware> logger,
            IOptions<ApiTokenConfigurations> options
        )
        {
            _next = next;
            _logger = logger;
            _options = options.Value;
        }

        public async Task InvokeAsync(
            HttpContext context,
            ProblemDetailsFactory problemDetailsFactory
        )
        {
            if (IsAllowedWithoutToken(context.Request.Path))
            {
                await _next(context);
                return;
            }

            if (
                !context.Request.Headers.TryGetValue(
                    HeaderNames.Authorization,
                    out var authorizationHeader
                )
            )
            {
                await RejectAsync(
                    context,
                    problemDetailsFactory,
                    "Authorization header is missing."
                );
                return;
            }

            var value = authorizationHeader.ToString();

            if (!value.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
            {
                await RejectAsync(
                    context,
                    problemDetailsFactory,
                    "Authorization header must use the Bearer scheme."
                );
                return;
            }

            var token = value[BearerPrefix.Length..].Trim();

            if (token.Length == 0)
            {
                await RejectAsync(context, problemDetailsFactory, "Bearer token is empty.");
                return;
            }

            var client = FindClient(token);

            if (client is null)
            {
                await RejectAsync(
                    context,
                    problemDetailsFactory,
                    "Bearer token is not recognised."
                );
                return;
            }

            context.User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    new[]
                    {
                        new Claim(ClaimTypes.Name, client.Name),
                        new Claim(ClaimTypes.Role, client.Role),
                    },
                    "ApiToken"
                )
            );

            await _next(context);
        }

        private bool IsAllowedWithoutToken(PathString path)
        {
            return _options.AllowedPaths.Any(allowed =>
                path.StartsWithSegments(allowed, StringComparison.OrdinalIgnoreCase)
            );
        }

        private ApiClient? FindClient(string token)
        {
            var candidate = Encoding.UTF8.GetBytes(token);
            ApiClient? match = null;

            foreach (var client in _options.Clients)
            {
                var expected = Encoding.UTF8.GetBytes(client.Token);

                if (CryptographicOperations.FixedTimeEquals(candidate, expected))
                {
                    match = client;
                }
            }

            return match;
        }

        private async Task RejectAsync(
            HttpContext context,
            ProblemDetailsFactory problemDetailsFactory,
            string reason
        )
        {
            _logger.LogWarning(
                "Rejected {Method} {Path} from {RemoteIpAddress}: {Reason}",
                context.Request.Method,
                context.Request.Path,
                context.Connection.RemoteIpAddress,
                reason
            );

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            context.Response.Headers.WWWAuthenticate = "Bearer";

            var problem = problemDetailsFactory.CreateProblemDetails(
                context,
                StatusCodes.Status401Unauthorized,
                title: "Unauthorized.",
                detail: reason
            );

            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}
