namespace MCart.Services.Product.Shared.Models
{
    public record PagedResponse<T>
        (
            IEnumerable<T> Items,
            int TotalCount,
            int PageNumber,
            int PageSize
        )
    {
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    }
}
