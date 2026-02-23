
using System.ComponentModel.DataAnnotations;

using MCart.Services.User.Shared.Enums;

namespace MCart.Services.User.DTOs.Request
{
    public record UpdateProfileRequestDto(
            [Required] string FirstName,
            [Required] string LastName,
            string? Phone,
            [Required] Gender Gender
        );
    
}
