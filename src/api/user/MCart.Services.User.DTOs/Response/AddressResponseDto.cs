using MCart.Services.User.Shared.Enums;

namespace MCart.Services.User.DTOs.Response
{
    public record AddressResponseDto(
            Guid Id,
            AddressLabel Label,
            string AddressLine1,
            string? AddressLine2,
            string City,
            string State,
            string PostalCode,
            string Country,
            bool IsDefault
        );
}
