using System;
using System.Collections.Generic;
using System.Text;

namespace MCart.Services.Product.DTOs
{
    public record SeedDatasetDto
        (
            string id,
            string gender,
            string masterCategory,
            string subCategory,
            string articleType,
            string baseColour,
            string season,
            string year,
            string usage,
            string productDisplayName
        );
}
