using System.Net;
using System.Text.Json;
using WMS.Domain.Exceptions;

namespace WMS.API.Middleware;

/// <summary>Converts unhandled/domain exceptions into consistent JSON problem responses.</summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next; _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var status = ex switch
            {
                NotFoundException => HttpStatusCode.NotFound,
                DomainException => HttpStatusCode.BadRequest,
                _ => HttpStatusCode.InternalServerError
            };
            if (status == HttpStatusCode.InternalServerError)
                _logger.LogError(ex, "Unhandled exception");

            context.Response.StatusCode = (int)status;
            context.Response.ContentType = "application/json";
            var payload = JsonSerializer.Serialize(new
            {
                error = ex.Message,
                status = (int)status
            });
            await context.Response.WriteAsync(payload);
        }
    }
}
