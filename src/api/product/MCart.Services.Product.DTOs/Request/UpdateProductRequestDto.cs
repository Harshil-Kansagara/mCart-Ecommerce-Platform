namespace MCart.Services.Product.DTOs.Request
{
    public record UpdateProductRequestDto
        (
            Guid Id,
            string Title,
            string Brand,
            decimal BasePrice,
            List<ProductAttributeDto> Specs,
            List<string> ImageUrls,
            string Status,
            int Version
        );
}
