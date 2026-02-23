using MCart.Services.User.Data.Entity;

namespace MCart.Services.User.Data.Interfaces
{
    public interface IUserAddressRepository
    {
        Task<IEnumerable<UserAddress>> GetAddressesByUserIdAsync(Guid userId);

        Task<UserAddress?> GetAddressByIdAsync(Guid id);

        Task<Guid> AddAddressAsync(UserAddress userAddress);

        Task UpdateAddressAsync(UserAddress userAddress);

        Task DeleteAddressAsync(UserAddress userAddress);
    }
}
