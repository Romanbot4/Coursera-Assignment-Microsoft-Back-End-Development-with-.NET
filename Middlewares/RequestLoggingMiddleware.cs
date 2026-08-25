using System.Diagnostics;

namespace UserManagementWebApi.Middlewares
{
    public class RequestLoggingMiddleware
    {
        private const string CorrelationIdHeader = "X-Correlation-ID";

        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(
            RequestDelegate next,
            ILogger<RequestLoggingMiddleware> logger
        )
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var correlationId = ResolveCorrelationId(context);

            context.Response.OnStarting(() =>
            {
                context.Response.Headers[CorrelationIdHeader] = correlationId;
                return Task.CompletedTask;
            });

            using (
                _logger.BeginScope(
                    new Dictionary<string, object> { ["CorrelationId"] = correlationId }
                )
            )
            {
                var stopwatch = Stopwatch.StartNew();

                _logger.LogInformation(
                    "Request {CorrelationId} {Method} {Path}{QueryString} received from {RemoteIpAddress} for {ClientName}.",
                    correlationId,
                    context.Request.Method,
                    context.Request.Path,
                    context.Request.QueryString,
                    context.Connection.RemoteIpAddress,
                    context.User.Identity?.Name ?? "anonymous"
                );

                try
                {
                    await _next(context);
                }
                catch (Exception)
                {
                    stopwatch.Stop();

                    _logger.LogWarning(
                        "Response {CorrelationId} {Method} {Path} faulted after {ElapsedMilliseconds} ms and will be reported as {StatusCode}.",
                        correlationId,
                        context.Request.Method,
                        context.Request.Path,
                        stopwatch.ElapsedMilliseconds,
                        StatusCodes.Status500InternalServerError
                    );

                    throw;
                }

                stopwatch.Stop();

                _logger.LogInformation(
                    "Response {CorrelationId} {Method} {Path} completed with {StatusCode} in {ElapsedMilliseconds} ms.",
                    correlationId,
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    stopwatch.ElapsedMilliseconds
                );
            }
        }

        private static string ResolveCorrelationId(HttpContext context)
        {
            if (context.Request.Headers.TryGetValue(CorrelationIdHeader, out var supplied))
            {
                var value = supplied.ToString();

                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            return context.TraceIdentifier;
        }
    }
}
