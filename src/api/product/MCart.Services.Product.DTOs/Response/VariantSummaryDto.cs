namespace MCart.Services.Product.DTOs.Response
{
    public record VariantSummaryDto
        (
            Guid Id,
            string Sku,
            string? ThumbnailUrl,
            string DisplayValue
        );
}
