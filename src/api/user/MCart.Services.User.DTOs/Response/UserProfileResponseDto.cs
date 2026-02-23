using MCart.Services.User.Shared.Enums;

namespace MCart.Services.User.DTOs.Response
{
    public record UserProfileResponseDto
        (
            Guid Id,
            string Email,
            string FirstName,
            string LastName,
            string? Phone,
            Gender Gender,
            string Status,
            DateTime CreatedAt
        );
}
