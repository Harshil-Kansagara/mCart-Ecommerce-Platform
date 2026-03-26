using MCart.Services.Product.Shared.Enums;

namespace MCart.Services.Product.DTOs
{
    public record ServiceResult<T>(
            bool Succeeded,
            T? Data,
            string? ErrorMessage = null,
            ServiceResultType ServiceResultType = ServiceResultType.Ok
        )
    {
        public static ServiceResult<T> Success(T data)
            => new(true, data, null, ServiceResultType.Ok);

        public static ServiceResult<T> Created(T data)
            => new(true, data, null, ServiceResultType.Created);

        public static ServiceResult<T> Failure(string message, ServiceResultType type = ServiceResultType.BadRequest)
            => new(false, default, message, type);
    }
}
