using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using MCart.Services.User.Data.Entity;
using MCart.Services.User.Data.Interfaces;
using MCart.Services.User.Data.UnitOfWork;
using MCart.Services.User.DTOs;
using MCart.Services.User.DTOs.Request;
using MCart.Services.User.DTOs.Response;
using MCart.Services.User.Services.Interfaces;
using MCart.Services.User.Services.Telemetry;
using MCart.Services.User.Shared.Enums;
using MCart.Services.User.Utils.Authentication;
using MCart.Services.User.Utils.Cache;
using MCart.Services.User.Utils.Identity;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace MCart.Services.User.Services
{
    public class AuthService : IAuthService
    {
        #region Private variables
        private readonly UserInstrumentation _userInstrumentation;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<AuthService> _logger;
        private readonly ITokenService _tokenService;
        private readonly IUserSessionRepository _userSessionRepository;
        private readonly IOptions<JwtOptions> _jwtOptions;
        private readonly ICacheService _cacheService;
        private readonly IOptions<FacebookOptions> _fbOptions;
        private readonly IOptions<TwitterOptions> _twitterOptions;
        private readonly IOptions<GoogleOptions> _googleOptions;
        private readonly HttpClient _httpClient;
        private readonly IUserIdentityRepository _userIdentityRepository;
        private readonly IHttpContextAccessor _httpContextAccessor;
        #endregion

        #region Constructor
        public AuthService(UserInstrumentation userInstrumentation,
                           IPasswordHasher<ApplicationUser> passwordHasher,
                           IUserRepository userRepository,
                           IUnitOfWork unitOfWork,
                           ILogger<AuthService> logger,
                           ITokenService tokenService,
                           IUserSessionRepository userSessionRepository,
                           IOptions<JwtOptions> options,
                           ICacheService cacheService,
                           IOptions<FacebookOptions> fbOptions,
                           HttpClient httpClient,
                           IUserIdentityRepository userIdentityRepository,
                           IOptions<TwitterOptions> twitterOptions,
                           IOptions<GoogleOptions> goolgeOptions,
                           IHttpContextAccessor httpContextAccessor)
        {
            _userInstrumentation = userInstrumentation;
            _passwordHasher = passwordHasher;
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _tokenService = tokenService;
            _userSessionRepository = userSessionRepository;
            _jwtOptions = options;
            _cacheService = cacheService;
            _fbOptions = fbOptions;
            _httpClient = httpClient;
            _userIdentityRepository = userIdentityRepository;
            _twitterOptions = twitterOptions;
            _googleOptions = goolgeOptions;
            _httpContextAccessor = httpContextAccessor;
        }
        #endregion

        #region Public methods
        public async Task<ServiceResult<AuthResponseDto>> LoginUserAsync(LoginRequestDto loginRequest, string? deviceInfo = null)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("AuthService.ExecuteLogin");

            var user = await _userRepository.GetUserByEmailAsync(loginRequest.Email);
            if (user == null)
            {
                _userInstrumentation.LoginFailureCounter.Add(1, new TagList { { "reason", "user_not_found" } });
                activity?.SetStatus(ActivityStatusCode.Error, "User not found");
                return ServiceResult<AuthResponseDto>.Failure("Invalid email or password");
            }

            var verificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, loginRequest.Password);
            if (verificationResult == PasswordVerificationResult.Failed)
            {
                _userInstrumentation.LoginFailureCounter.Add(1, new TagList { { "reason", "wrong_password" } });
                activity?.SetStatus(ActivityStatusCode.Error, "Password mismatch");
                return ServiceResult<AuthResponseDto>.Failure("Invalid email or password");
            }

            var authResponse = await CreateInternalSessionAsync(user!, deviceInfo, loginRequest.RememberMe);

            activity?.SetTag("cache.session_saved", true);

            _logger.LogInformation("User {UserId} logged in. Session cached in Redis.", user.Id);

            return ServiceResult<AuthResponseDto>.Success(authResponse);
        }


        public async Task<ServiceResult<Guid>> RegisterUserAsync(RegisterRequestDto registerRequest)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("AuthService.ExecuteRegistration");
            _logger.LogDebug("Validating business rules for {Email}", registerRequest.Email);

            if (registerRequest.RequestedRole == ApplicationRole.Admin)
            {
                var isRequesterAdmin = _httpContextAccessor.HttpContext?.User.IsInRole(ApplicationRole.Admin.ToString()) ?? false;

                if (!isRequesterAdmin)
                {
                    _logger.LogCritical("SECURITY ALERT: Unauthorized Admin registration attempt for {Email}.", registerRequest.Email);

                    // Tag the trace as a security violation for Jaeger/GCP Trace
                    activity?.SetTag("security.violation", true);
                    activity?.SetStatus(ActivityStatusCode.Error, "Unauthorized Role Escalation");

                    return ServiceResult<Guid>.Failure("You do not have permission to register as an administrator.");
                }
            }

            var existingUser = await _userRepository.GetUserByEmailAsync(registerRequest.Email);

            return await _unitOfWork.ExecuteWithRetryAsync(async () =>
            {
                try
                {
                    Guid userId;

                    if (existingUser != null)
                    {
                        var alreadyInRole = existingUser.Roles.Any(r => r.ApplicationRole == registerRequest.RequestedRole);

                        if (alreadyInRole)
                        {
                            return new ServiceResult<Guid>(false, Guid.Empty, $"This user is already registered with the {registerRequest.RequestedRole} role.");
                        }

                        userId = existingUser.Id;
                        await _userRepository.AddUserRoleAsync(new UserRoleMapping
                        {
                            UserId = userId,
                            ApplicationRole = registerRequest.RequestedRole
                        });

                        _logger.LogInformation("Role {Role} added to existing identity {Email}", registerRequest.RequestedRole, registerRequest.Email);

                        return new ServiceResult<Guid>(true, existingUser.Id);
                    }
                    else
                    {
                        var user = new ApplicationUser()
                        {
                            Email = registerRequest.Email,
                            FirstName = registerRequest.FirstName,
                            LastName = registerRequest.LastName,
                            Gender = registerRequest.Gender,
                            PhoneNumber = registerRequest.Phone,
                            Status = UserStatus.Active,
                            CreatedAt = DateTime.UtcNow,
                        };

                        user.PasswordHash = _passwordHasher.HashPassword(user, registerRequest.Password);

                        var newUserId = await _userRepository.AddUserAsync(user);

                        var userRoleMapping = new UserRoleMapping()
                        {
                            UserId = newUserId,
                            ApplicationRole = ApplicationRole.Customer
                        };

                        await _userRepository.AddUserRoleAsync(userRoleMapping);

                        _userInstrumentation.UserRegisteredCounter.Add(1, new TagList { { "status", "success" }, { "gender", registerRequest.Gender.ToString() } });

                        return new ServiceResult<Guid>(true, newUserId);
                    }
                }
                catch (Exception ex)
                {
                    activity?.AddException(ex);
                    activity?.SetStatus(ActivityStatusCode.Error, ex.Message);

                    _logger.LogError(ex, "Registration failed for {Email}", registerRequest.Email);
                    throw;
                }
            });
        }

        public async Task<ServiceResult<AuthResponseDto>> RefreshTokenAsync(string expiredToken, 
                                                                            string refreshToken)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("AuthService.ExecuteRefreshToken");
            try
            {
                // 1. Validate
                var principal = await _tokenService.GetPrincipalFromExpiredTokenAsync(expiredToken);
                if (principal == null)
                {
                    _logger.LogWarning("Token Refresh Rejected: Cryptographic signature mismatch.");
                    return ServiceResult<AuthResponseDto>.Failure("Invalid session.");
                }

                var userIdClaim = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                if (!Guid.TryParse(userIdClaim, out var userId))
                {
                    return ServiceResult<AuthResponseDto>.Failure("Invalid token claims.");
                }

                // 2. Hash the incoming Refresh Token to find it in the DB
                var tokenHash = HashToken(refreshToken);
                var cacheKey = $"session:{tokenHash}";

                // 3. Check redis first
                var cachedSession = await _cacheService.GetAsync<SessionCacheDto>(cacheKey);

                string? deviceInfo;
                bool isPersistent;

                if (cachedSession != null)
                {
                    _logger.LogInformation("Redis Cache Hit for session refresh. User: {UserId}", userId);
                    activity?.SetTag("cache.hit", true);

                    deviceInfo = cachedSession.DeviceInfo;
                    isPersistent = cachedSession.IsPersistent;

                    await _cacheService.RemoveAsync(cacheKey);
                    
                }
                else
                {
                    // 4. Fallback: Find valid session in PostgreSQL
                    _logger.LogWarning("Redis Cache Miss/Inconsistency. Falling back to SQL for User: {UserId}", userId);
                    activity?.SetTag("cache.hit", false);

                    var session = await _userSessionRepository.GetSessionByTokenHashAsync(tokenHash);

                    // 5. Security Validations
                    if (session == null 
                        || session.UserId != userId 
                        || session.ExpiresAt <= DateTime.UtcNow)
                    {
                        _logger.LogWarning("Refresh token attempt failed: Invalid or expired session for User {UserId}", userId);
                        _userInstrumentation.LoginFailureCounter.Add(1, new TagList { { "reason", "invalid_refresh_token" } });
                        return ServiceResult<AuthResponseDto>.Failure("Session expired. Please login again.");
                    }

                    deviceInfo = session.DeviceInfo;
                    isPersistent = session.IsPersistent;

                    await _userSessionRepository.DeleteUserSessionAsync(session);
                }

                // 6. Execution: Token Rotation
                var user = await _userRepository.GetByIdWithRolesAsync(userId);

                var authReponse = await CreateInternalSessionAsync(user!, deviceInfo, isPersistent);

                activity?.SetTag("cache.session_saved", true);
                _logger.LogInformation("Token refreshed successfully for User {UserId}", userId);

                return ServiceResult<AuthResponseDto>.Success(authReponse);
            }
            catch (Exception ex)
            {
                activity?.AddException(ex);
                _logger.LogError(ex, "Unexpected error during token refresh.");
                return ServiceResult<AuthResponseDto>.Failure("Internal security error.");
            }
        }


        public async Task<ServiceResult<bool>> LogoutUserAsync(string refreshToken)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("AuthService.ExecuteLogout");

            var tokenHash = HashToken(refreshToken);

            await _cacheService.RemoveAsync($"session:{tokenHash}");
            activity?.SetTag("cache.invalidated", true);

            var session = await _userSessionRepository.GetSessionByTokenHashAsync(tokenHash);
            if (session != null)
            {
                await _userSessionRepository.DeleteUserSessionAsync(session);
                activity?.SetTag("db.session_deleted", true);
            }
            else
            {
                _logger.LogWarning("Logout: No active session found in DB for hash {Hash}", tokenHash);
                activity?.SetTag("db.session_deleted", false);
            }

            return ServiceResult<bool>.Success(true);
        }

        public async Task<ServiceResult<bool>> ForgotPasswordAsync(ForgotPasswordRequestDto forgotPasswordRequest)
        {
            /*using var activity = _userInstrumentation.ActivitySource.StartActivity("AuthService.ExecuteForgotPassword");

            // 1. Fetch User (Silent fail if not found to prevent enumeration)
            var user = await _userRepository.GetUserByEmailAsync(forgotPasswordRequest.Email);

            if (user == null)
            {
                _logger.LogInformation("Forgot password requested for non-existent email: {Email}", forgotPasswordRequest.Email);
                return ServiceResult<bool>.Success(true);
            }

            // 2. Generate a secure random token
            var resetToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var tokenHash = HashToken(resetToken);

            // 3. Update User with Reset Metadata
            user.PasswordResetTokenHash = tokenHash;
            user.PasswordResetExpiry = DateTime.UtcNow.AddHours(2); // 2-hour window
            await _userRepository.UpdateUserAsync(user);

            _userInstrumentation.PasswordResetRequestedCounter.Add(1);
            _logger.LogInformation("Password reset token generated and outbox event created for {UserId}", user.Id);

            You will need to add two fields to your ApplicationUser entity in the Data project (if not already there):
            string? PasswordResetTokenHash
            DateTime? PasswordResetExpiry

            return ServiceResult<bool>.Success(true);*/

            throw new NotImplementedException();
        }

        public async Task<ServiceResult<bool>> ResetPasswordAsync(ResetPasswordRequestDto resetPasswordRequest)
        {
            /*using var activity = _userInstrumentation.ActivitySource.StartActivity("AuthService.ExecuteResetPassword");

            // 1. Hash the incoming raw token to find the user
            var incomingTokenHash = HashToken(resetPasswordRequest.Token);

            var user = await _userRepository.GetUserByResetTokenHashAsync(incomingTokenHash);

            // 2. Security Checks
            if (user == null || user.PasswordResetExpiry < DateTime.UtcNow)
            {
                _logger.LogWarning("Reset Password Failed: Token invalid or expired.");
                activity?.SetStatus(ActivityStatusCode.Error, "Invalid Token");
                return ServiceResult<bool>.Failure("The reset link is invalid or has expired.");
            }

            return await _unitOfWork.ExecuteWithRetryAsync(async () =>
            {
                // 3. Update Password
                user.PasswordHash = _passwordHasher.HashPassword(user, resetPasswordRequest.NewPassword);

                // 4. SECURITY CLEANUP: Clear reset metadata and revoke all active sessions
                user.PasswordResetTokenHash = null;
                user.PasswordResetExpiry = null;

                await _userRepository.UpdateUserAsync(user);

                // 5. Invalidate all sessions (Force re-login on all devices)
                await _userSessionRepository.DeleteAllSessionsForUserAsync(user.Id);
                await _cacheService.RemoveByPrefixAsync($"session:*"); 

                _userInstrumentation.PasswordResetSuccessCounter.Add(1);
                _logger.LogInformation("Password successfully reset for User {UserId}", user.Id);

                return ServiceResult<bool>.Success(true);
            });*/

            throw new NotImplementedException();
        }

        public async Task<ServiceResult<string>> GetExternalLoginUrlAsync(AuthProvider authProvider, 
                                                                          CancellationToken ct = default)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("AuthService.GenerateExternalUrl");

            activity?.SetTag("auth.provider", authProvider.ToString());

            // 1. Generate a secure random 'state' to prevent CSRF attacks
            var state = Guid.NewGuid().ToString("N");
            activity?.SetTag("auth.state", state);

            var codeVerifier = Microsoft.AspNetCore.WebUtilities.Base64UrlTextEncoder.Encode(RandomNumberGenerator.GetBytes(32));
            var codeChallenge = CreateCodeChallenge(codeVerifier);

            var stateMetadata = new ExternalAuthStateDto(authProvider.ToString(), codeVerifier);
            await _cacheService.SetAsync($"auth_state:{state}", stateMetadata, TimeSpan.FromMinutes(5), ct);

            var fbQueryParams = new Dictionary<string, string?>
            {
                ["client_id"] = _fbOptions.Value.AppId,
                ["redirect_uri"] = _fbOptions.Value.CallbackUrl,
                ["state"] = state,
                ["scope"] = "email,public_profile",
                ["code_challenge"] = codeChallenge,
                ["code_challenge_method"] = "S256"
            };

            var twitterQueryParams = new Dictionary<string, string?>
            {
                ["client_id"] = _twitterOptions.Value.ClientId,
                ["redirect_uri"] = _twitterOptions.Value.CallbackUrl,
                ["response_type"] = "code",
                ["scope"] = "users.read tweet.read email offline.access",
                ["state"] = state,
                ["code_challenge"] = codeChallenge,
                ["code_challenge_method"] = "S256"
            };

            string redirectUrl = authProvider switch
            {
                AuthProvider.Facebook => QueryHelpers.AddQueryString("https://www.facebook.com/v19.0/dialog/oauth", fbQueryParams),

                AuthProvider.Google =>
                    $"https://accounts.google.com/o/oauth2/v2/auth?" +
                    $"client_id={_googleOptions.Value.ClientId}&" +
                    $"redirect_uri={Uri.EscapeDataString(_googleOptions.Value.CallbackUrl)}&" +
                    $"response_type=code&" +
                    $"scope=openid%20profile%20email&" +
                    $"state={state}&" +
                    $"code_challenge={codeChallenge}&" +
                    $"code_challenge_method=S256&" +
                    $"access_type=offline",

                AuthProvider.Twitter => QueryHelpers.AddQueryString("https://twitter.com/i/oauth2/authorize", twitterQueryParams),

                _ => string.Empty
            };

            if (string.IsNullOrEmpty(redirectUrl))
            {
                _logger.LogWarning("Configuration is missing for: {AuthProvider}", authProvider.ToString());
                activity?.SetStatus(ActivityStatusCode.Error, $"Configuration is missing for {authProvider.ToString()}");
                return ServiceResult<string>.Failure($"Configuration missing for {authProvider.ToString()}");
            }

            return ServiceResult<string>.Success(redirectUrl);
        }

        public async Task<ServiceResult<AuthResponseDto>> HandleExternalCallbackAsync(string code, 
                                                                                      string state, 
                                                                                      string? deviceInfo = null)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("AuthService.HandleExternalCallback");

            var externalAuthState = await _cacheService.GetAsync<ExternalAuthStateDto>($"auth_state:{state}");
            if (externalAuthState == null 
                || string.IsNullOrEmpty(externalAuthState.AuthProvider) 
                || !Enum.TryParse<AuthProvider>(externalAuthState.AuthProvider, out var provider))
            {
                _logger.LogWarning("Callback failed: State {State} not found or expired.", state);
                activity?.SetStatus(ActivityStatusCode.Error, $"Callback failed: State {state} not found or expired");
                return ServiceResult<AuthResponseDto>.Failure("Invalid or expired session.");
            }

            await _cacheService.RemoveAsync($"auth_state:{state}");

            activity?.SetTag("auth.provider", provider.ToString());

            try
            {
                ExternalUserDisplayDto externalUser = provider switch
                {
                    AuthProvider.Facebook => await GetFacebookUserAsync(code, externalAuthState.CodeVerifier),
                    AuthProvider.Google => await GetGoogleUserAsync(code, externalAuthState.CodeVerifier),
                    AuthProvider.Twitter => await GetTwitterUserAsync(code, externalAuthState.CodeVerifier),
                    _ => throw new NotSupportedException($"Provider {provider} not implemented.")
                };

                activity?.SetTag("auth.external_id", externalUser.ExternalId);

                return await _unitOfWork.ExecuteWithRetryAsync(async () =>
                {
                    var identity = await _userIdentityRepository.GetExternalIdentityAsync(provider, externalUser.ExternalId);
                    ApplicationUser? user;

                    if (identity == null)
                    {
                        user = await _userRepository.GetUserByEmailAsync(externalUser.Email);

                        if (user == null)
                        {
                            activity?.SetTag("auth.is_new_user", identity == null);

                            user = new ApplicationUser
                            {
                                Email = externalUser.Email,
                                FirstName = externalUser.FirstName,
                                LastName = externalUser.LastName,
                                Gender = Gender.Unknown,
                                Status = UserStatus.Active,
                                CreatedAt = DateTime.UtcNow,
                                TokenValidAfter = DateTime.UtcNow,
                                PasswordHash = _passwordHasher.HashPassword(null!, Guid.NewGuid().ToString()) // Random hash since password is not used
                            };

                            await _userRepository.AddUserAsync(user);
                            await _userRepository.AddUserRoleAsync(new UserRoleMapping { UserId = user.Id, ApplicationRole = ApplicationRole.Customer });
                        }

                        var userIdentity = new UserIdentity
                        {
                            AuthProvider = externalUser.Provider,
                            AuthProviderId = externalUser.ExternalId,
                            UserId = user.Id,
                            CreatedAt = DateTime.UtcNow
                        };
                        await _userIdentityRepository.LinkExternalIdentityAsync(userIdentity);
                    }
                    else
                    {
                        user = await _userRepository.GetByIdWithRolesAsync(identity.UserId);
                    }

                    var result = await CreateInternalSessionAsync(user!, deviceInfo);

                    activity?.SetTag("cache.session_saved", true);

                    _logger.LogInformation("User {UserId} logged in. Session cached in Redis.", user!.Id);

                    return ServiceResult<AuthResponseDto>.Success(result);
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "External callback failed for provider {Provider}", provider);
                activity?.AddException(ex);
                return ServiceResult<AuthResponseDto>.Failure("Authentication with social provider failed.");
            }
        }
        #endregion

        #region Private methods
        private static string CreateCodeChallenge(string codeVerifier)
        {
            // SHA256 Hash of the verifier
            using var sha256 = SHA256.Create();
            var challengeBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(codeVerifier));

            // Base64URL encode the hash
            return Microsoft.AspNetCore.WebUtilities.Base64UrlTextEncoder.Encode(challengeBytes);
        }

        private async Task<ExternalUserDisplayDto> GetFacebookUserAsync(string code, string codeVerifier)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("AuthService.FetchFacebookProfile");

            var tokenResponse = await _httpClient.GetFromJsonAsync<FacebookTokenResponse>(
                                    $"https://graph.facebook.com/v19.0/oauth/access_token?" +
                                    $"client_id={_fbOptions.Value.AppId}&redirect_uri={_fbOptions.Value.CallbackUrl}&" +
                                    $"client_secret={_fbOptions.Value.AppSecret}&code={code}&code_verifier={codeVerifier}");

            var profile = await _httpClient.GetFromJsonAsync<FacebookProfileDto>(
                                    $"https://graph.facebook.com/me?fields=id,email,first_name,last_name,gender&access_token={tokenResponse!.AccessToken}");

            return new ExternalUserDisplayDto(profile!.Id, profile.Email, profile.FirstName, profile.LastName, AuthProvider.Facebook);
        }

        private async Task<ExternalUserDisplayDto> GetGoogleUserAsync(string code, string codeVerifier)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("AuthService.FetchGoogleProfile");

            // 1. Exchange Code for ID Token
            var tokenRequest = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["code"] = code,
                ["client_id"] = _googleOptions.Value.ClientId,
                ["client_secret"] = _googleOptions.Value.ClientSecret,
                ["redirect_uri"] = _googleOptions.Value.CallbackUrl,
                ["grant_type"] = "authorization_code",
                ["code_verifier"] = codeVerifier
            });

            var response = await _httpClient.PostAsync("https://oauth2.googleapis.com/token", tokenRequest);
            var tokenData = await response.Content.ReadFromJsonAsync<JsonElement>();

            // 2. Extract and Decode ID Token (JWT)
            // No second API call needed - Google sends profile in the JWT
            var idToken = tokenData.GetProperty("id_token").GetString();
            var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(idToken);

            return new ExternalUserDisplayDto(
                ExternalId: jwt.Subject,
                Email: jwt.Claims.First(c => c.Type == "email").Value,
                FirstName: jwt.Claims.First(c => c.Type == "given_name").Value,
                LastName: jwt.Claims.First(c => c.Type == "family_name").Value,
                Provider: AuthProvider.Google
            );
        }

        private async Task<ExternalUserDisplayDto> GetTwitterUserAsync(string code, 
                                                                       string codeVerifier)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("AuthService.FetchTwitterProfile");

            // 1. Thread-Safe Token Exchange
            var request = new HttpRequestMessage(HttpMethod.Post, "https://api.twitter.com/2/oauth2/token");
            var authHeader = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_twitterOptions.Value.ClientId}:{_twitterOptions.Value.ClientSecret}"));

            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", authHeader);
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = _twitterOptions.Value.ClientId,
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["redirect_uri"] = _twitterOptions.Value.CallbackUrl,
                ["code_verifier"] = codeVerifier
            });

            var tokenResponse = await _httpClient.SendAsync(request); // Use SendAsync for per-request headers
            var tokenData = await tokenResponse.Content.ReadFromJsonAsync<TwitterTokenResponseDto>();

            // 2. Fetch User Profile
            var profileRequest = new HttpRequestMessage(HttpMethod.Get, "https://api.twitter.com/2/users/me?user.fields=id,name,username");
            profileRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenData!.AccessToken);

            var profileResponse = await _httpClient.SendAsync(profileRequest);
            var profile = await profileResponse.Content.ReadFromJsonAsync<TwitterProfileResponseDto>();

            // Logic to split names...
            var names = profile!.Data.Name.Split(' ', 2);

            return new ExternalUserDisplayDto(
                profile.Data.Id,
                $"{profile.Data.Username}@twitter.mcart.com",
                names[0],
                names.Length > 1 ? names[1] : string.Empty,
                AuthProvider.Twitter);
        }

        private async Task<AuthResponseDto> CreateInternalSessionAsync(ApplicationUser user, string? deviceInfo, bool rememberMe = false)
        {
            var roles = user.Roles.Select(r => r.ApplicationRole.ToString()).ToList();
            var accessToken = _tokenService.GenerateAccessToken(user, roles);
            var refreshToken = _tokenService.GenerateRefreshToken();
            var tokenHash = HashToken(refreshToken);

            int expiryDays = rememberMe ? 30 : _jwtOptions.Value.RefreshTokenExpirationDays;
            var expiryTimeSpan = TimeSpan.FromDays(expiryDays);
            var expiryDate = DateTime.UtcNow.Add(expiryTimeSpan);

            var newSession = new UserSession
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                RefreshTokenHash = tokenHash,
                DeviceInfo = deviceInfo,
                IsPersistent = rememberMe,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = expiryDate
            };
            await _userSessionRepository.AddUserSessionAsync(newSession);

            await _cacheService.SetAsync($"session:{tokenHash}", new SessionCacheDto(user.Id, deviceInfo, rememberMe, DateTime.UtcNow), expiryTimeSpan);

            return new AuthResponseDto(accessToken, refreshToken, expiryDate);
        }

        private static string HashToken(string token)
        {
            using var sha256 = SHA256.Create();
            return Convert.ToBase64String(sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token)));
        }
        #endregion
    }
}
