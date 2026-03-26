namespace MCart.Services.Product.DTOs.Response
{
    public record ApiResponse<T>(
            bool Success,
            T? Data,
            string? Message = null,
            string? TraceId = null
        );
}
