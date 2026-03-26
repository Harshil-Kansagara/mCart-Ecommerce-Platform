using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MCart.Services.Product.Web.API.Middleware
{
    public class ValidationFilter : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (!context.ModelState.IsValid)
            {
                var errors = context.ModelState
                    .Where(x => x.Value?.Errors.Count > 0)
                    .ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray()
                    );

                // Returns a standardized "Problem Details" response
                context.Result = new BadRequestObjectResult(new ValidationProblemDetails(errors!)
                {
                    Title = "Validation Failed",
                    Detail = "One or more validation errors occurred."
                });
                return;
            }
            await next();
        }
    }
}
