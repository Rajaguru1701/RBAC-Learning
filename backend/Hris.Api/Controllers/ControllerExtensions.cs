using Hris.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace Hris.Api.Controllers;

public static class ControllerExtensions
{
    public static ActionResult ToActionResult<T>(this ControllerBase controller, ServiceResult<T> result) =>
        result.Status switch
        {
            ServiceStatus.Ok => controller.Ok(result.Data),
            ServiceStatus.Created => controller.StatusCode(StatusCodes.Status201Created, result.Data),
            ServiceStatus.NotFound => controller.NotFound(new { message = result.Error }),
            ServiceStatus.Forbidden => controller.StatusCode(StatusCodes.Status403Forbidden, new { message = result.Error }),
            ServiceStatus.Conflict => controller.Conflict(new { message = result.Error }),
            _ => controller.BadRequest(new { message = result.Error })
        };
}
