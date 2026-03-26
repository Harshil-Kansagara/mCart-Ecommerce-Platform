using System;
using System.Collections.Generic;
using System.Text;

namespace MCart.Services.Product.DTOs.Request
{
    public record CreateProductRequestDto
        (
            string Sku,
            string Title,
            string Brand,
            string Gender,
            string CategoryId,
            decimal BasePrice,
            List<ProductAttributeDto> Specs,
            List<string> ImageUrls
        );
}
