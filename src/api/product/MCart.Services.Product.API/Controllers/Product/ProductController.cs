using System.Diagnostics;

using MCart.Services.Product.DTOs.Request;
using MCart.Services.Product.DTOs.Response;
using MCart.Services.Product.Services.Interfaces;
using MCart.Services.Product.Services.Telemetry;
using MCart.Services.Product.Shared.Models;
using MCart.Services.Product.Web.API.Controllers.Base;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MCart.Services.Product.Web.API.Controllers.Product
{
    [Route(_baseUrl)]
    [ApiController]
    public class ProductController : BaseController
    {
        #region Private variables
        private const string _baseUrl = "products";
        private readonly IProductService _productService;
        private readonly ProductInstrumentation _instrumentation;
        private readonly ILogger<ProductController> _logger;
        #endregion

        public ProductController(IProductService productService,
                                 ProductInstrumentation instrumentation,
                                 ILogger<ProductController> logger)
        {
            _productService = productService;
            _instrumentation = instrumentation;
            _logger = logger;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetProductsAsync([FromQuery] ProductQueryParameters query)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("Product.GetCatalog");

            var result = await _productService.GetCatalogAsync(query);
            return ProcessResult(result);
        }

        [AllowAnonymous]
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetProductByIdAsync(Guid id)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("Product.GetById");
            activity?.SetTag("product.id", id);

            var result = await _productService.GetProductByIdAsync(id);
            return ProcessResult(result);
        }

        [AllowAnonymous]
        [HttpGet("slug/{slug}")]
        public async Task<IActionResult> GetProductBySlugAsync(string slug)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("Product.PublicGetBySlug");

            // Scoped logging for SEO performance analysis
            using (_logger.BeginScope(new Dictionary<string, object> { ["Slug"] = slug }))
            {
                var result = await _productService.GetProductBySlugAsync(slug);
                return ProcessResult(result);
            }
        }

        [AllowAnonymous]
        [HttpGet("popular")]
        public async Task<IActionResult> GetPopularProductsAsync()
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("Product.GetPopularLanding");

            var result = await _productService.GetPopularProductsAsync();
            return ProcessResult(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> CreateProductAsync([FromBody] CreateProductRequestDto request)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("Product.AdminCreate");

            using (_logger.BeginScope(new Dictionary<string, object> { ["Sku"] = request.Sku }))
            {
                var result = await _productService.CreateProductAsync(request);
                return ProcessResult(result); // Returns 201 Created
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> UpdateProductAsync(Guid id, [FromBody] UpdateProductRequestDto request)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("Product.AdminUpdate");

            // 1. Cross-Validation
            if (id != request.Id)
            {
                activity?.SetStatus(ActivityStatusCode.Error, "ID Mismatch");
                return BadRequest(new ApiResponse<bool>(
                                        Success: false,
                                        Data: false,
                                        Message: "Route ID and Body ID must match.",
                                        TraceId: activity?.Id
                                  ));
            }

            using (_logger.BeginScope(new Dictionary<string, object> { ["ProductId"] = id }))
            {
                var result = await _productService.UpdateProductAsync(request);

                // 2. Semantic Result (409 Conflict if version mismatch, 200 OK if success)
                return ProcessResult(result);
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteProductAsync(Guid id)
        {
            using var activity = _instrumentation.ActivitySource.StartActivity("Product.AdminDelete");

            using (_logger.BeginScope(new Dictionary<string, object> { ["ProductId"] = id }))
            {
                var result = await _productService.DeleteProductAsync(id);

                // Semantic: Return 204 No Content for a successful deletion
                if (result.Succeeded) return NoContent();

                return ProcessResult(result);
            }
        }
    }
}
