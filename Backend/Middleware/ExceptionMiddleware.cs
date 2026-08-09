using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using VSBians.API.Configuration;
using VSBians.API.DTOs.Common;

namespace VSBians.API.Middleware;

/// <summary>
/// Centralized exception handler. Catches all unhandled exceptions and returns
/// a consistent ApiResponse error envelope. Stack traces are never exposed in production.
/// </summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly AppSettings _appSettings;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ExceptionMiddleware(
        RequestDelegate next,
        ILogger<ExceptionMiddleware> logger,
        IOptions<AppSettings> appSettings)
    {
        _next = next;
        _logger = logger;
        _appSettings = appSettings.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        _logger.LogError(exception, "Unhandled exception for {Method} {Path}",
            context.Request.Method, context.Request.Path);

        var (statusCode, message) = exception switch
        {
            ArgumentException       => (HttpStatusCode.BadRequest,          exception.Message),
            InvalidOperationException => (HttpStatusCode.BadRequest,        exception.Message),
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized,    "Unauthorized access"),
            KeyNotFoundException    => (HttpStatusCode.NotFound,            exception.Message),
            _                       => (HttpStatusCode.InternalServerError, "An unexpected error occurred")
        };

        var response = ApiResponse<object>.Fail(
            message: message,
            statusCode: (int)statusCode,
            errors: _appSettings.ShowDetailedErrors
                ? new List<string> { exception.ToString() }
                : null
        );

        context.Response.ContentType = "application/json";
        context.Response.StatusCode  = (int)statusCode;

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, _jsonOptions));
    }
}
