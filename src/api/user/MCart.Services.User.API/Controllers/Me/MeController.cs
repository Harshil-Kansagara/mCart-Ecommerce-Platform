using System.Diagnostics;

using MCart.Services.User.DTOs.Request;
using MCart.Services.User.DTOs.Response;
using MCart.Services.User.Services.Interfaces;
using MCart.Services.User.Services.Telemetry;
using MCart.Services.User.Web.API.Controllers.Base;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace MCart.Services.User.Web.API.Controllers.Me
{
    [ApiController]
    [Route(_baseUrl)]
    public class MeController : BaseController
    {
        #region Private variable
        private const string _baseUrl = "me";
        private readonly IUserService _userService;
        private readonly UserInstrumentation _userInstrumentation;
        private readonly ILogger<MeController> _logger;
        #endregion

        #region Constructor
        public MeController(IUserService userService,
                            UserInstrumentation userInstrumentation,
                            ILogger<MeController> logger)
        {
            _userService = userService;
            _userInstrumentation = userInstrumentation;
            _logger = logger;
        }
        #endregion

        #region Public action methods
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetCurrentUserAsync()
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Me.GetProfile");

            var userId = CurrentUserId;
            activity?.SetTag("user.id", userId);

            using (_logger.BeginScope(new Dictionary<string, object> { ["UserId"] = userId }))
            {
                _logger.LogInformation("Customer requesting profile data.");

                var result = await _userService.GetUserProfileAsync(userId);
                return ProcessResult(result);
            }
        }

        [Authorize]
        [HttpPut]
        public async Task<IActionResult> UpdateCurrentUserAsync([FromBody] UpdateProfileRequestDto request)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Me.UpdateProfile");
            var userId = CurrentUserId; // From BaseController

            // Scoped logging for troubleshooting
            using (_logger.BeginScope(new Dictionary<string, object> { ["UserId"] = userId }))
            {
                _logger.LogInformation("Attempting to update profile for user {UserId}", userId);

                var result = await _userService.UpdateUserProfileAsync(userId, request);
                return ProcessResult(result);
            }
        }

        [Authorize(Roles="Customer")]
        [HttpGet("addresses")]
        public async Task<IActionResult> GetAddressesAsync()
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Me.GetAddresses");
            var userId = CurrentUserId;
            activity?.SetTag("user.id", userId);

            using(_logger.BeginScope(new Dictionary<string, object> { ["UserId"] = userId }))
            {
                _logger.LogInformation("Customer retrieving saved addresses.");

                var result = await _userService.GetUserAddressesAsync(userId);
                return ProcessResult(result);
            }
        }

        [Authorize(Roles = "Customer")]
        [HttpPost("addresses")]
        public async Task<IActionResult> AddAddressesAsync([FromBody] AddressRequestDto request)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Me.AddAddresses");
            var userId = CurrentUserId;
            activity?.SetTag("user.id", userId);

            using (_logger.BeginScope(new Dictionary<string, object> { ["UserId"] = userId }))
            {
                _logger.LogInformation("Customer adding new address.");

                var result = await _userService.AddAddressesAsync(userId, request);
                return ProcessResult(result);
            }
        }

        [Authorize(Roles = "Customer")]
        [HttpPut("addresses/{id}")]
        public async Task<IActionResult> UpdateAddressAsync([FromRoute] Guid id, [FromBody]AddressRequestDto request)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Me.UpdateAddress");

            if (request.Id.HasValue && id != request.Id.Value)
            {
                _logger.LogWarning("Security Alert: ID Mismatch. Route ID: {RouteId}, Body ID: {BodyId}", id, request.Id);
                activity?.SetStatus(ActivityStatusCode.Error, $"ID Mismatch. RoutId {id} and Body ID: {request.Id}");
                return BadRequest(new ApiResponse<bool>(
                                    Success: false,
                                    Data: false,
                                    Message: "The ID in the URL does not match the ID in the request body.",
                                    TraceId: activity?.Id)
                                 );
            }

            using (_logger.BeginScope(new Dictionary<string, object> { ["AddressId"] = id }))
            {
                _logger.LogInformation("Updating an address.");
                var result = await _userService.UpdateAddressesAsync(CurrentUserId, request);
                return ProcessResult(result);
            }
        }

        [Authorize(Roles = "Customer")]
        [HttpDelete("addresses/{id}")]
        public async Task<IActionResult> DeleteAddressAsync([FromRoute] Guid id)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("Me.DeleteAddress");

            using (_logger.BeginScope(new Dictionary<string, object> { ["AddressId"] = id }))
            {
                _logger.LogInformation("Deleting an address.");
                var result = await _userService.DeleteAddressesAsync(CurrentUserId, id);
                return ProcessResult(result);
            }
        }
        #endregion
    }
}
