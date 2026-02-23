namespace MCart.Services.User.Utils.Identity
{
    public class JwtOptions
    {
        public const string SectionName = "Jwt";
        public string Secret { get; init; } = string.Empty;
        public string Issuer { get; init; } = string.Empty;
        public string Audience { get; init; } = string.Empty;
        public int AccessTokenExpirationMinutes { get; init; }
        public int RefreshTokenExpirationDays { get; init; }
    }
}
