using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

using MCart.Services.User.Data.Entity;
using MCart.Services.User.Services.Interfaces;
using MCart.Services.User.Utils.Identity;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MCart.Services.User.Services
{
    public class TokenService(IOptions<JwtOptions> jwtOptions) : ITokenService
    {
        public string GenerateAccessToken(ApplicationUser user,
                                          IEnumerable<string> roles) 
        {
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Email, user.Email),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new(JwtRegisteredClaimNames.Name, user.FirstName + " " +  user.LastName),
            };

            // Standard RBAC: Add roles as claims
            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Value.Secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            ClaimsIdentity claimsIdentity = new(claims, JwtBearerDefaults.AuthenticationScheme);

            SecurityTokenDescriptor tokenDescriptor = new()
            {
                Subject = claimsIdentity,
                Expires = DateTime.UtcNow.AddMinutes(jwtOptions.Value.AccessTokenExpirationMinutes),
                SigningCredentials = creds,
                Issuer = jwtOptions.Value.Issuer,
                IssuedAt = DateTime.UtcNow,
                Audience = jwtOptions.Value.Audience,
            };

            var tokenHandler = new JsonWebTokenHandler
            {
                SetDefaultTimesOnTokenCreation = false
            };

            return tokenHandler.CreateToken(tokenDescriptor);
        }

        public string GenerateRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        public async Task<ClaimsPrincipal?> GetPrincipalFromExpiredTokenAsync(string token)
        {
            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Value.Secret)),
                ValidateLifetime = false, 
                ValidIssuer = jwtOptions.Value.Issuer,
                ValidAudience = jwtOptions.Value.Audience
            };

            var tokenHandler = new JsonWebTokenHandler();
            var result = await tokenHandler.ValidateTokenAsync(token, tokenValidationParameters);

            if (!result.IsValid)
            {
                return null;
            }

            if (result.SecurityToken is not JsonWebToken jwtToken 
                || !jwtToken.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            {
                return null;
            }

            return new ClaimsPrincipal(result.ClaimsIdentity);
        }
    }
}
