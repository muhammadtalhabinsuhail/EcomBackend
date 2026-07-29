using EcomBackend.DTOs.Common;
using Microsoft.AspNetCore.Mvc;

namespace EcomBackend.Controllers;

/// <summary>
/// Shared base for every API controller (INHERITANCE). Centralises the
/// ApiResponse-wrapping helpers so each controller action stays a one-liner
/// and every error the frontend receives has the same { success, message }
/// shape the toast handler expects.
/// </summary>
[ApiController]
public abstract class BaseApiController : ControllerBase
{
    protected IActionResult Success<T>(T data, string message = "Request successful")
        => Ok(ApiResponse<T>.Ok(data, message));

    protected IActionResult NotFoundResponse(string message)
        => NotFound(ApiResponse<object>.Fail(message));

    protected IActionResult BadRequestResponse(string message, List<string>? errors = null)
        => BadRequest(ApiResponse<object>.Fail(message, errors));

    protected IActionResult ServerErrorResponse(string message)
        => StatusCode(500, ApiResponse<object>.Fail(message));
}
