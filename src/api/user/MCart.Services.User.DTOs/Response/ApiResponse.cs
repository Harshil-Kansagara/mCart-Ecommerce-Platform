namespace MCart.Services.User.DTOs.Response
{
    public record ApiResponse<T>(
            bool Success,
            T? Data,
            string? Message = null,
            string? TraceId = null
        );
}
