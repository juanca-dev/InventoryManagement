using System.Net;
using System.Text.Json;

namespace InventoryDB.Middleware
{
    // Catches any unhandled exception anywhere in the request pipeline, logs the
    // full details (stack trace included) to the file log, and returns a clean,
    // generic JSON error to the client instead of leaking a .NET stack trace to
    // whoever is using the app.
    public class ExceptionLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionLoggingMiddleware> _logger;

        public ExceptionLoggingMiddleware(RequestDelegate next, ILogger<ExceptionLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Excepción no controlada en {Method} {Path}",
                    context.Request.Method, context.Request.Path);

                context.Response.ContentType = "application/json";
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

                var payload = JsonSerializer.Serialize(new
                {
                    message = "Ocurrió un error inesperado. Si persiste, avisa al administrador."
                });

                await context.Response.WriteAsync(payload);
            }
        }
    }
}
