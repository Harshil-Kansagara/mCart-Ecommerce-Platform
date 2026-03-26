using MCart.Services.Product.Services.Interfaces;
using MCart.Services.Product.Services.Telemetry;
using MCart.Services.Product.Web.API.Controllers.Base;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MCart.Services.Product.Web.API.Controllers.Category
{
    [Route(_baseUrl)]
    [ApiController]
    public class CategoryController : BaseController
    {
        #region Private variables
        private const string _baseUrl = "categories";
        private readonly ICategoryService _categoryService;
        private readonly ProductInstrumentation _instrumentation;
        private readonly ILogger<CategoryController> _logger;
        #endregion

        public CategoryController(ICategoryService categoryService,
                                 ProductInstrumentation instrumentation,
                                 ILogger<CategoryController> logger)
        {
            _categoryService = categoryService;
            _instrumentation = instrumentation;
            _logger = logger;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetTreeAsync()
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("Category.GetTree");
            var result = await _categoryService.GetFullTreeAsync();
            return ProcessResult(result);
        }
    }
}
