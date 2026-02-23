using System;
using Microsoft.AspNetCore.Http;

namespace MCart.Services.User.Utils.Extensions
{
    public static class CookieExtensions
    {
        private const string RefreshTokenCookieName = "mcart_refresh_token";

        public static string? GetRefreshTokenCookie(this HttpRequest request)
        {
            return request.Cookies[RefreshTokenCookieName];
        }

        public static void SetRefreshTokenCookie(this HttpResponse response, string token, DateTime expires)
        {
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Expires = expires,
                Path = "/api/v1/auth"
            };

            response.Cookies.Append(RefreshTokenCookieName, token, cookieOptions);
        }

        public static void DeleteRefreshTokenCookie(this HttpResponse response)
        {
            response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = "/api/v1/auth"
            });
        }
    }
}
