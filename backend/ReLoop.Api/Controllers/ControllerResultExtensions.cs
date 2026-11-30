using Microsoft.AspNetCore.Mvc;
using ReLoop.Api.Services;

namespace ReLoop.Api.Controllers;

internal static class ControllerResultExtensions
{
    public static IActionResult ToActionResult<T>(this ControllerBase controller, ServiceResult<T> result)
    {
        if (result.IsSuccess)
        {
            return controller.Ok(result.Value);
        }

        return result.Error!.Type switch
        {
            ServiceErrorType.NotFound => controller.NotFound(new { message = result.Error.Message }),
            ServiceErrorType.ValidationError => controller.BadRequest(new { message = result.Error.Message }),
            ServiceErrorType.Conflict => controller.Conflict(new { message = result.Error.Message }),
            _ => controller.BadRequest(new { message = result.Error.Message })
        };
    }
}
