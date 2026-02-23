using System.ComponentModel.DataAnnotations;

namespace MCart.Services.User.DTOs.Request
{
    public record LoginRequestDto
        (
            [Required][EmailAddress] string Email,
            [Required] string Password,
            bool RememberMe = false
        );
}
