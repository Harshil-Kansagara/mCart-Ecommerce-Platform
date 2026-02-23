namespace MCart.Services.User.Utils.Authentication
{
    public class GoogleOptions
    {
        public const string SectionName = "Authentication:Google";
        public string ClientId { get; init; } = string.Empty;
        public string ClientSecret { get; init; } = string.Empty;
        public string CallbackUrl { get; init; } = string.Empty;
    }
}
