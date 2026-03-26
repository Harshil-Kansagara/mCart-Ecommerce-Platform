using System;
using System.Collections.Generic;
using System.Text;

namespace MCart.Services.Product.DTOs.Response
{
    public record CategoryResponseDto(
        string Id,
        string Name,
        string Slug,
        string Path,
        int Level,
        List<CategoryResponseDto> Children
    );
}
