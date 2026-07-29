namespace EcomBackend.DTOs.Common;

/// <summary>
/// Uniform envelope for every API response so the frontend can always do:
///   if (!res.success) toast.error(res.message)
/// Generic so it can wrap any payload type (encapsulation of "response shape"
/// away from callers — they never touch raw exceptions or EF errors).
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; private set; }
    public string? Message { get; private set; }
    public T? Data { get; private set; }
    public List<string>? Errors { get; private set; }

    private ApiResponse() { }

    public static ApiResponse<T> Ok(T data, string message = "Request successful")
        => new() { Success = true, Message = message, Data = data };

    public static ApiResponse<T> Fail(string message, List<string>? errors = null)
        => new() { Success = false, Message = message, Errors = errors, Data = default };
}
