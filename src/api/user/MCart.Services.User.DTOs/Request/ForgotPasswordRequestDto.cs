using System.ComponentModel.DataAnnotations;

namespace MCart.Services.User.DTOs.Request
{
    public record ForgotPasswordRequestDto([Required] string Email);
}
