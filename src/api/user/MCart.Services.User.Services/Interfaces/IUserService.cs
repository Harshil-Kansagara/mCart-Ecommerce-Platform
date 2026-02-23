using System;
using System.Collections.Generic;
using System.Text;

using MCart.Services.User.DTOs;
using MCart.Services.User.DTOs.Request;
using MCart.Services.User.DTOs.Response;

namespace MCart.Services.User.Services.Interfaces
{
    public interface IUserService
    {
        Task<ServiceResult<UserProfileResponseDto>> GetUserProfileAsync(Guid userId);

        Task<ServiceResult<bool>> UpdateUserProfileAsync(Guid userId, UpdateProfileRequestDto dto);

        Task<ServiceResult<IEnumerable<AddressResponseDto>>> GetUserAddressesAsync(Guid userId);

        Task<ServiceResult<Guid>> AddAddressesAsync(Guid userId, AddressRequestDto addressRequest);

        Task<ServiceResult<bool>> UpdateAddressesAsync(Guid userId, AddressRequestDto addressRequest);

        Task<ServiceResult<bool>> DeleteAddressesAsync(Guid userId, Guid addressId);
    }
}
