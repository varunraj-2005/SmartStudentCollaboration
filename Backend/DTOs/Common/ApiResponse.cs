namespace VSBians.API.DTOs.Common;

/// <summary>
/// Standard API response envelope used across all endpoints.
/// All controllers return this type to ensure a consistent shape.
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<string>? Errors { get; set; }
    public int StatusCode { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // ─── Factory helpers ──────────────────────────────────────────────────────

    public static ApiResponse<T> Ok(T data, string message = "Success")
        => new() { Success = true, Message = message, Data = data, StatusCode = 200 };

    public static ApiResponse<T> Created(T data, string message = "Created successfully")
        => new() { Success = true, Message = message, Data = data, StatusCode = 201 };

    public static ApiResponse<T> Fail(string message, int statusCode = 400, List<string>? errors = null)
        => new() { Success = false, Message = message, StatusCode = statusCode, Errors = errors };

    public static ApiResponse<T> NotFound(string message = "Resource not found")
        => Fail(message, 404);

    public static ApiResponse<T> Unauthorized(string message = "Unauthorized")
        => Fail(message, 401);

    public static ApiResponse<T> Forbidden(string message = "Access denied")
        => Fail(message, 403);

    public static ApiResponse<T> Conflict(string message)
        => Fail(message, 409);

    public static ApiResponse<T> ServerError(string message = "An internal error occurred")
        => Fail(message, 500);
}

/// <summary>
/// Non-generic variant for responses that have no data payload.
/// </summary>
public class ApiResponse : ApiResponse<object>
{
    public static ApiResponse Ok(string message = "Success")
        => new() { Success = true, Message = message, StatusCode = 200 };

    public static ApiResponse Created(string message = "Created successfully")
        => new() { Success = true, Message = message, StatusCode = 201 };

    public new static ApiResponse Fail(string message, int statusCode = 400, List<string>? errors = null)
        => new() { Success = false, Message = message, StatusCode = statusCode, Errors = errors };

    public new static ApiResponse NotFound(string message = "Resource not found")
        => Fail(message, 404);

    public new static ApiResponse Unauthorized(string message = "Unauthorized")
        => Fail(message, 401);

    public new static ApiResponse Forbidden(string message = "Access denied")
        => Fail(message, 403);

    public new static ApiResponse Conflict(string message)
        => Fail(message, 409);
}
