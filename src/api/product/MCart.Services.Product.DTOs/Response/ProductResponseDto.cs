using System;
using System.Collections.Generic;
using System.Text;

namespace MCart.Services.Product.DTOs.Response
{
    public record ProductResponseDto
        (
            Guid Id,
            string Sku,
            string Title,
            string Gender,
            decimal Price,
            string? ThumbnailUrl,
            List<string> ImageUrls,
            List<ProductAttributeDto> Specs,
            string Status,
            int Version
        );
}
