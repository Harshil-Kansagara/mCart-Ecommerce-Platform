using System.ComponentModel.DataAnnotations;

namespace MCart.Services.User.DTOs.Request
{
    public record ResetPasswordRequestDto
    ([Required] string Token, [Required] string NewPassword);
}
