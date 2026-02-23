using System.ComponentModel.DataAnnotations;

using MCart.Services.User.Shared.Enums;

namespace MCart.Services.User.DTOs.Request
{
    public record RegisterRequestDto
    (
        [Required][EmailAddress] string Email,

        [Required][MinLength(8)] string Password,

        [Required] string FirstName,

        [Required] string LastName,

        [Required] string Phone,

        [Required] Gender Gender,

        ApplicationRole RequestedRole = ApplicationRole.Customer
    );
}
