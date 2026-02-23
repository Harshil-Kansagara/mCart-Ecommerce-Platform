namespace MCart.Services.User.DTOs.Response
{
    public record AuthResponseDto
    (
        string AccessToken,
        string RefreshToken,
        DateTime ExpiresAt
    );
}
