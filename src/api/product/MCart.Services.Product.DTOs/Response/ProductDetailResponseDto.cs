namespace MCart.Services.Product.DTOs.Response
{
    public record ProductDetailResponseDto(
            ProductResponseDto MainProduct,
            List<VariantSummaryDto> AvailableVariants
        );
}
