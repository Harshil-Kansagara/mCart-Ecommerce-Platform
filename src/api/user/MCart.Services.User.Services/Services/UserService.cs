using System.Diagnostics;

using MCart.Services.User.Data.Entity;
using MCart.Services.User.Data.Interfaces;
using MCart.Services.User.Data.UnitOfWork;
using MCart.Services.User.DTOs;
using MCart.Services.User.DTOs.Request;
using MCart.Services.User.DTOs.Response;
using MCart.Services.User.Services.Interfaces;
using MCart.Services.User.Services.Telemetry;
using MCart.Services.User.Shared.Enums;

using Microsoft.Extensions.Logging;

namespace MCart.Services.User.Services
{
    public class UserService : IUserService
    {
        #region Private variables
        private readonly IUserRepository _userRepository;
        private readonly ILogger<UserService> _logger;
        private readonly UserInstrumentation _userInstrumentation;
        private readonly IUserAddressRepository _userAddressRepository;
        private readonly IUnitOfWork _unitOfWork;
        #endregion

        #region Constructor
        public UserService(IUserRepository userRepository,
                           ILogger<UserService> logger,
                           UserInstrumentation userInstrumentation,
                           IUserAddressRepository userAddressRepository,
                           IUnitOfWork unitOfWork)
        {
            _userRepository = userRepository;
            _logger = logger;
            _userInstrumentation = userInstrumentation;
            _userAddressRepository = userAddressRepository;
            _unitOfWork = unitOfWork;
        }
        #endregion

        public async Task<ServiceResult<UserProfileResponseDto>> GetUserProfileAsync(Guid userId)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("UserService.ExecuteGetProfile");
            activity?.SetTag("user.id", userId);

            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null)
            {
                _logger.LogWarning("Profile fetch failed: User {UserId} not found.", userId);
                activity?.SetStatus(ActivityStatusCode.Error, "User not found");
                return ServiceResult<UserProfileResponseDto>.Failure("User profile not found.", ServiceResultType.NotFound);
            }

            var profile = new UserProfileResponseDto(
                user.Id,
                user.Email,
                user.FirstName,
                user.LastName,
                user.PhoneNumber,
                user.Gender,
                user.Status.ToString(),
                user.CreatedAt
            );

            _logger.LogInformation("Profile retrieved for User {UserId}", userId);
            return ServiceResult<UserProfileResponseDto>.Success(profile);
        }

        public async Task<ServiceResult<bool>> UpdateUserProfileAsync(Guid userId, UpdateProfileRequestDto dto)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("UserService.ExecuteUpdateProfile");
            activity?.SetTag("user.id", userId);

            return await _unitOfWork.ExecuteWithRetryAsync(async () =>
            {
                var user = await _userRepository.GetByIdAsync(userId);

                if (user == null)
                {
                    _logger.LogWarning("Profile fetch failed: User {UserId} not found.", userId);
                    activity?.SetStatus(ActivityStatusCode.Error, "User not found");
                    return ServiceResult<bool>.Failure("User profile not found.", ServiceResultType.NotFound);
                }

                user.FirstName = dto.FirstName;
                user.LastName = dto.LastName;
                user.PhoneNumber = dto.Phone;
                user.Gender = dto.Gender;

                await _userRepository.UpdateUserAsync(user);
                await _unitOfWork.CommitAsync();

                _logger.LogInformation("Profile updated successfully for User {UserId}", userId);
                return ServiceResult<bool>.Success(true);
            });
        }

        public async Task<ServiceResult<IEnumerable<AddressResponseDto>>> GetUserAddressesAsync(Guid userId)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("UserService.ExecuteGetAddresses");
            activity?.SetTag("user.id", userId);

            _logger.LogDebug("Fetching addresses for user {UserId}", userId);

            var addresses = await _userAddressRepository.GetAddressesByUserIdAsync(userId);

            var response = addresses.Select(a => new AddressResponseDto(
                a.Id,
                a.AddressLabel,
                a.AddressLine1,
                a.AddressLine2,
                a.City,
                a.State,
                a.PostalCode,
                a.Country,
                a.IsDefault
            ));

            activity?.SetTag("address.count", response.Count());

            return ServiceResult<IEnumerable<AddressResponseDto>>.Success(response);
        }

        public async Task<ServiceResult<Guid>> AddAddressesAsync(Guid userId, AddressRequestDto addressRequest)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("UserService.ExecuteAddAddress");
            activity?.SetTag("user.id", userId);

            var existingAddresses = await _userAddressRepository.GetAddressesByUserIdAsync(userId);
            if (existingAddresses.Count() >= 10)
            {
                _logger.LogWarning("Address limit reached (max 10) for {UserId}", userId);
                activity?.SetStatus(ActivityStatusCode.Error, "Address limit reached (max 10).");
                return ServiceResult<Guid>.Failure("Address limit reached (max 10).", ServiceResultType.BadRequest);
            }

            return await _unitOfWork.ExecuteWithRetryAsync(async () =>
            {
                if (addressRequest.IsDefault)
                {
                    var currentDefault = existingAddresses.SingleOrDefault(x => x.IsDefault);
                    if (currentDefault != null)
                    {
                        currentDefault.IsDefault = false;
                        await _userAddressRepository.UpdateAddressAsync(currentDefault);
                        _logger.LogInformation("Unsetting previous default address {Id} for user {UserId}", currentDefault.Id, userId);
                    }
                }

                var address = new UserAddress
                {
                    UserId = userId,
                    AddressLabel = addressRequest.Label,
                    AddressLine1 = addressRequest.AddressLine1,
                    AddressLine2 = addressRequest.AddressLine2,
                    City = addressRequest.City,
                    State = addressRequest.State,
                    PostalCode = addressRequest.PostalCode,
                    Country = addressRequest.Country,
                    IsDefault = addressRequest.IsDefault || !existingAddresses.Any()
                };

                var newAddressId = await _userAddressRepository.AddAddressAsync(address);

                _logger.LogInformation("New address {AddressId} added for user {UserId}", newAddressId, userId);
                return ServiceResult<Guid>.Created(newAddressId);
            });
        }

        public async Task<ServiceResult<bool>> UpdateAddressesAsync(Guid userId, 
                                                                    AddressRequestDto addressRequest)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("UserService.ExecuteUpdateAddress");
            activity?.SetTag("user.id", userId);
            activity?.SetTag("address.id", addressRequest.Id);

            var address = await _userAddressRepository.GetAddressByIdAsync(addressRequest.Id!.Value);

            if (address == null)
            {
                _logger.LogWarning("Address fetch failed: Address {AddressId} not found.", addressRequest.Id);
                activity?.SetStatus(ActivityStatusCode.Error, "Address not found");
                return ServiceResult<bool>.Failure("Address not found.", ServiceResultType.NotFound);
            }

            if (address.UserId != userId)
            {
                _logger.LogWarning("Unauthorized update attempt: User {UserId} tried to update Address {AddressId}", userId, addressRequest.Id);
                activity?.SetStatus(ActivityStatusCode.Error, "Unauthorized address update attempt");
                return ServiceResult<bool>.Failure("Unauthorized address update attempt.", ServiceResultType.BadRequest);
            }

            return await _unitOfWork.ExecuteWithRetryAsync(async () =>
            {
                if (addressRequest.IsDefault && !address.IsDefault)
                {
                    var existingAddresses = await _userAddressRepository.GetAddressesByUserIdAsync(userId);
                    var currentDefault = existingAddresses.FirstOrDefault(a => a.IsDefault);
                    if (currentDefault != null)
                    {
                        currentDefault.IsDefault = false;
                        await _userAddressRepository.UpdateAddressAsync(currentDefault);
                    }
                }

                address.AddressLabel = addressRequest.Label;
                address.AddressLine1 = addressRequest.AddressLine1;
                address.AddressLine2 = addressRequest.AddressLine2;
                address.City = addressRequest.City;
                address.State = addressRequest.State;
                address.PostalCode = addressRequest.PostalCode;
                address.Country = addressRequest.Country;
                address.IsDefault = addressRequest.IsDefault;

                await _userAddressRepository.UpdateAddressAsync(address);

                _logger.LogInformation("Address {AddressId} updated for User {UserId}", addressRequest.Id, userId);
                return ServiceResult<bool>.Success(true);
            });
        }

        public async Task<ServiceResult<bool>> DeleteAddressesAsync(Guid userId,
                                                                    Guid addressId)
        {
            using var activity = _userInstrumentation.ActivitySource.StartActivity("UserService.ExecuteDeleteAddress");
            activity?.SetTag("user.id", userId);
            activity?.SetTag("address.id", addressId);

            var address = await _userAddressRepository.GetAddressByIdAsync(addressId);

            if (address == null)
            {
                _logger.LogWarning("Address fetch failed: Address {AddressId} not found.", addressId);
                activity?.SetStatus(ActivityStatusCode.Error, "Address not found");
                return ServiceResult<bool>.Failure("Address not found.", ServiceResultType.NotFound);
            }

            if (address.UserId != userId)
            {
                _logger.LogWarning("Unauthorized update attempt: User {UserId} tried to delete Address {AddressId}", userId, addressId);
                activity?.SetStatus(ActivityStatusCode.Error, "Unauthorized address delete attempt");
                return ServiceResult<bool>.Failure("Unauthorized address delete attempt.", ServiceResultType.BadRequest);
            }

            return await _unitOfWork.ExecuteWithRetryAsync(async () =>
            {
                if (address.IsDefault)
                {
                    var remainingAddresses = (await _userAddressRepository.GetAddressesByUserIdAsync(userId))
                                             .Where(a => a.Id != addressId)
                                             .ToList();

                    if (remainingAddresses.Any())
                    {
                        var newDefault = remainingAddresses[0];
                        newDefault.IsDefault = true;
                        await _userAddressRepository.UpdateAddressAsync(newDefault);
                        _logger.LogInformation("Promoted address {AddressId} to Default for user {UserId}", newDefault.Id, userId);
                    }
                }

                await _userAddressRepository.DeleteAddressAsync(address);

                _logger.LogInformation("Address {AddressId} deleted by User {UserId}", addressId, userId);
                return ServiceResult<bool>.Success(true);
            });        
        }
    }
}
