using MCart.Services.User.DTOs;
using MCart.Services.User.DTOs.Request;
using MCart.Services.User.DTOs.Response;
using MCart.Services.User.Shared.Enums;

namespace MCart.Services.User.Services.Interfaces
{
    public interface IAuthService
    {
        Task<ServiceResult<AuthResponseDto>> LoginUserAsync(LoginRequestDto loginRequest, string? deviceInfo = null);

        Task<ServiceResult<Guid>> RegisterUserAsync(RegisterRequestDto registerRequest);

        Task<ServiceResult<AuthResponseDto>> RefreshTokenAsync(string expiredToken, string refreshToken);

        Task<ServiceResult<bool>> LogoutUserAsync(string refreshToken);

        Task<ServiceResult<bool>> ForgotPasswordAsync(ForgotPasswordRequestDto forgotPasswordRequest);

        Task<ServiceResult<bool>> ResetPasswordAsync(ResetPasswordRequestDto resetPasswordRequest);

        Task<ServiceResult<string>> GetExternalLoginUrlAsync(AuthProvider authProvider, CancellationToken ct = default);

        Task<ServiceResult<AuthResponseDto>> HandleExternalCallbackAsync(string code, string state, string? deviceInfo = null);
    }
}
