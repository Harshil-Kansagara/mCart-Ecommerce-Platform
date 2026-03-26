
using MCart.Services.Product.DTOs;
using MCart.Services.Product.DTOs.Request;
using MCart.Services.Product.DTOs.Response;
using MCart.Services.Product.Shared.Models;

namespace MCart.Services.Product.Services.Interfaces
{
    public interface IProductService
    {
        Task<ServiceResult<PagedResponse<ProductResponseDto>>> GetCatalogAsync(ProductQueryParameters query);

        Task<ServiceResult<ProductDetailResponseDto>> GetProductByIdAsync(Guid id);

        Task<ServiceResult<Guid>> CreateProductAsync(CreateProductRequestDto dto);

        Task<ServiceResult<bool>> UpdateProductAsync(UpdateProductRequestDto dto);

        Task<ServiceResult<ProductDetailResponseDto>> GetProductBySlugAsync(string slug);

        Task<ServiceResult<bool>> DeleteProductAsync(Guid id);

        Task<ServiceResult<List<ProductResponseDto>>> GetPopularProductsAsync();
    }
}
