
namespace MCart.Services.Product.Shared.Models
{
    public record ProductQueryParameters
        (
            string? SearchTerm = null,
            string? Gender = null,
            string? CategoryId = null,
            decimal? MinPrice = null,
            decimal? MaxPrice = null,
            Dictionary<string, string>? Filters = null,
            int PageNumber = 1,
            int PageSize = 20,
            string SortBy = "newest"
        );
}
