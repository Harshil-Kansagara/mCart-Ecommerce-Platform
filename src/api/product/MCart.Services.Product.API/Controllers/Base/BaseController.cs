using MCart.Services.Product.DTOs;
using MCart.Services.Product.DTOs.Response;
using MCart.Services.Product.Shared.Enums;

using Microsoft.AspNetCore.Mvc;

namespace MCart.Services.Product.Web.API.Controllers.Base
{
    [ApiController]
    public abstract class BaseController : ControllerBase
    {
        protected Guid CurrentUserId => User.Identity?.IsAuthenticated == true
                        ? Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!)
                        : Guid.Empty;

        protected IActionResult ProcessResult<T>(ServiceResult<T> result)
        {
            var response = new ApiResponse<T>(
                Success: result.Succeeded,
                Data: result.Data,
                Message: result.ErrorMessage,
                TraceId: System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier
            );



            return result.ServiceResultType switch
            {
                // Success Mappings
                ServiceResultType.Ok => Ok(response),
                ServiceResultType.Created => StatusCode(StatusCodes.Status201Created, response),
                ServiceResultType.Accepted => Accepted(response),

                // Failure Mappings
                ServiceResultType.NotFound => NotFound(response),
                ServiceResultType.Unauthorized => Unauthorized(response),
                ServiceResultType.Forbidden => StatusCode(StatusCodes.Status403Forbidden, response),
                ServiceResultType.Conflict => Conflict(response),
                ServiceResultType.InternalError => StatusCode(StatusCodes.Status500InternalServerError, response),

                // Default
                _ => BadRequest(response)
            };
        }
    }
}
