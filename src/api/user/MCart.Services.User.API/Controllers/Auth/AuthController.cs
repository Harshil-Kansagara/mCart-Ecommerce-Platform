using System.Diagnostics;
using System.Net;

using MCart.Services.User.DTOs;
using MCart.Services.User.DTOs.Request;
using MCart.Services.User.DTOs.Response;
using MCart.Services.User.Services.Interfaces;
using MCart.Services.User.Services.Telemetry;
using MCart.Services.User.Shared.Constants;
using MCart.Services.User.Shared.Enums;
using MCart.Services.User.Utils.Extensions;
using MCart.Services.User.Web.API.Controllers.Base;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MCart.Services.User.Web.API.Controllers.Auth
{
    [ApiController]
    [Route(_baseUrl)]
    public class AuthController : BaseController
    {
        #region Private variables
        private const string _baseUrl = "auth";
        private readonly IAuthService _authService;
        private readonly UserInstrumentation _userInstrumentation;
        private readonly ILogger<AuthController> _logger;
        private readonly IConfiguration _configuration;
        #endregion

        #region Constructor
        public AuthController(ILogger<AuthController> logger,
                              IAuthService authService,
                              UserInstrumentation userInstrumentation,
                              IConfiguration configuration)
        {
            _logger = logger;
            _authService = authService;
            _userInstrumentation = userInstrumentation;
            _configuration = configuration;
        }
        #endregion

        #region Public Action Methods
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> RegisterAsync([FromBody] RegisterRequestDto request)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Auth.Register");
            activity?.SetTag("user.email", request.Email);

            using (_logger.BeginScope(new Dictionary<string, object> { ["UserEmail"] = request.Email }))
            {
                _logger.LogInformation("Processing registration request.");
                var result = await _authService.RegisterUserAsync(request);

                if (!result.Succeeded)
                {
                    activity?.SetStatus(ActivityStatusCode.Error, result.ErrorMessage);
                    return BadRequest(result);
                }

                return StatusCode((int)HttpStatusCode.Created, result.Data);
            }
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> LoginAsync([FromBody] LoginRequestDto request)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Auth.Login");
            activity?.SetTag("user.email", request.Email);

            using(_logger.BeginScope(new Dictionary<string, object> 
            { 
                ["UserEmail"] = request.Email,
                ["ClientIP"] = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"
            }))
            {
                _logger.LogInformation("Processing login request");
                string? userAgent = Request.Headers.UserAgent;
                var result = await _authService.LoginUserAsync(request, userAgent);

                if (!result.Succeeded)
                {
                    _logger.LogWarning("Login failed for user: {Reason}", result.ErrorMessage);
                    activity?.SetStatus(ActivityStatusCode.Error, result.ErrorMessage);
                    return Unauthorized(result);
                }

                Response.SetRefreshTokenCookie(result.Data!.RefreshToken, result.Data.ExpiresAt);
                return Ok(new { accessToken = result.Data.AccessToken });
            }
        }

        [AllowAnonymous]
        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshAsync([FromHeader(Name = "Authorization")] string authorization)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Auth.Refresh");

            using (_logger.BeginScope(new Dictionary<string, object> { ["Action"] = "TokenRotation" }))
            {
                _logger.LogInformation("Processing refreshing token request.");

                var refreshToken = Request.GetRefreshTokenCookie();
                if (string.IsNullOrEmpty(refreshToken))
                {
                    return Unauthorized(ServiceResult<AuthResponseDto>.Failure("Session missing."));
                }

                // Extract and call service
                var result = await _authService.RefreshTokenAsync(authorization.GetRawToken(), refreshToken);

                if (!result.Succeeded)
                {
                    Response.DeleteRefreshTokenCookie();
                    activity?.SetStatus(ActivityStatusCode.Error, result.ErrorMessage);
                    return Unauthorized(result);
                }

                Response.SetRefreshTokenCookie(result.Data!.RefreshToken, result.Data.ExpiresAt);
                return Ok(new { accessToken = result.Data.AccessToken });
            }
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> LogoutAsync()
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Auth.Logout");
            activity?.SetTag("user.id", CurrentUserId);

            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["UserId"] = CurrentUserId,
                ["Action"] = "UserLogout"
            }))
            {
                _logger.LogInformation("Processing logout request for user {UserId}", CurrentUserId);

                var refreshToken = Request.GetRefreshTokenCookie();
                if (string.IsNullOrEmpty(refreshToken))
                {
                    return Unauthorized(ServiceResult<AuthResponseDto>.Failure("Session missing."));
                }

                var result = await _authService.LogoutUserAsync(refreshToken);

                if (!result.Succeeded)
                {
                    _logger.LogWarning("Logout incomplete: {Message}", result.ErrorMessage);
                    activity?.SetStatus(ActivityStatusCode.Error, result.ErrorMessage);
                    return Ok(result);
                }

                _logger.LogInformation("User {UserId} logged out successfully.", CurrentUserId);
                Response.DeleteRefreshTokenCookie();
                return Ok(result.Data);
            }
        }

        [AllowAnonymous]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPasswordAsync([FromBody] ForgotPasswordRequestDto request)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Auth.ForgotPassword");

            using (_logger.BeginScope(new Dictionary<string, object> { ["UserEmail"] = request.Email }))
            {
                await _authService.ForgotPasswordAsync(request);

                return Ok(new { message = "If your email is in our system, you will receive a reset link shortly." });
            }
        }

        [AllowAnonymous]
        [HttpPut("reset-password")]
        public async Task<IActionResult> ResetPasswordAsync([FromBody] ResetPasswordRequestDto request)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Auth.ResetPassword");

            var result = await _authService.ResetPasswordAsync(request);

            if (!result.Succeeded)
            {
                activity?.SetStatus(ActivityStatusCode.Error, result.ErrorMessage);
                return BadRequest(result);
            }

            return Ok(new { message = "Your password has been reset successfully. Please log in with your new password." });
        }

        [AllowAnonymous]
        [HttpGet("external-login/{provider}")]
        public async Task<IActionResult> GetExternalLoginProviderAsync(string provider)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Auth.ExternalLoginProvider");

            if (!Enum.TryParse<AuthProvider>(provider, ignoreCase: true, out var authProvider))
            {
                _logger.LogWarning("Unsupported auth provider requested: {Provider}", provider);
                activity?.SetStatus(ActivityStatusCode.Error, $"{authProvider} is not supported");
                return BadRequest(ServiceResult<string>.Failure($"Provider '{authProvider}' is not supported."));
            }

            activity?.SetTag("auth.provider", authProvider.ToString());

            using (_logger.BeginScope(new Dictionary<string, object> { ["AuthProvider"] = provider }))
            {
                _logger.LogInformation("Initiating external login flow");
                var result = await _authService.GetExternalLoginUrlAsync(authProvider);

                if (!result.Succeeded)
                {
                    activity?.SetStatus(ActivityStatusCode.Error, result.ErrorMessage);
                    return BadRequest(result);
                }

                return Redirect(result.Data!);
            }
        }

        [AllowAnonymous]
        [HttpGet("external-callback")]
        public async Task<IActionResult> GetExternalCallbackAsync([FromQuery] string code, 
                                                                  [FromQuery] string state)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Auth.ExternalCallback");

            var result = await _authService.HandleExternalCallbackAsync(code, state, Request.Headers.UserAgent);

            if (!result.Succeeded)
            {
                activity?.SetStatus(ActivityStatusCode.Error, result.ErrorMessage);
                return Redirect($"{_configuration[Constants.OriginFrontendLinks]}/login?error={result.ErrorMessage}");
            }

            Response.SetRefreshTokenCookie(result.Data!.RefreshToken, result.Data.ExpiresAt);

            var spaRedirectUrl = $"{_configuration[Constants.OriginFrontendLinks]}/auth-callback#token={result.Data.AccessToken}";

            _logger.LogInformation("External login successful. Redirecting to Angular application.");
            return Redirect(spaRedirectUrl);
        }
        #endregion
    }
}
