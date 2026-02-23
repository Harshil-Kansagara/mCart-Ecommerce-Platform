namespace MCart.Services.User.Utils.Authentication
{
    public class FacebookOptions
    {
        public const string SectionName = "Authentication:Facebook";
        public string AppId { get; init; } = string.Empty;
        public string AppSecret { get; init; } = string.Empty;

        public string CallbackUrl { get; init; } = string.Empty;
    }
}
