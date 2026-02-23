using MCart.Services.User.Shared.Constants;

namespace MCart.Services.User.Utils.Extensions
{
    public static class AuthExtensions
    {
        public static string GetRawToken(this string authorizationHeader)
        {
            return authorizationHeader.StartsWith(Constants.BearerPrefix, StringComparison.OrdinalIgnoreCase)
                    ? authorizationHeader[Constants.BearerPrefix.Length..].Trim()
                    : authorizationHeader;
        }
    }
}
