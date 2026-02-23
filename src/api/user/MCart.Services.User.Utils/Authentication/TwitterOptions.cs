namespace MCart.Services.User.Utils.Authentication
{
    public class TwitterOptions
    {
        public const string SectionName = "Authentication:Twitter";
        public string ClientId { get; init; } = string.Empty;
        public string ClientSecret { get; init; } = string.Empty;
        public string CallbackUrl { get; init; } = string.Empty;
    }
}
