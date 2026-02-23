using System.Security.Claims;

using MCart.Services.User.Data.Entity;

namespace MCart.Services.User.Services.Interfaces
{
    public interface ITokenService
    {
        string GenerateAccessToken(ApplicationUser user, IEnumerable<string> roles);

        string GenerateRefreshToken();

        Task<ClaimsPrincipal?> GetPrincipalFromExpiredTokenAsync(string token);
    }
}
