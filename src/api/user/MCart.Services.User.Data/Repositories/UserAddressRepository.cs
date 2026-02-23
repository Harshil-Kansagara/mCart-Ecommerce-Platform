using MCart.Services.User.Data.AppDbContext;
using MCart.Services.User.Data.Entity;
using MCart.Services.User.Data.Interfaces;

using Microsoft.EntityFrameworkCore;

namespace MCart.Services.User.Data.Repositories
{
    public class UserAddressRepository : IUserAddressRepository
    {
        #region Private variables
        private readonly UserDbContext _userDbContext;
        #endregion

        #region Constructor
        public UserAddressRepository(UserDbContext userDbContext)
        {
            _userDbContext = userDbContext;
        }
        #endregion

        public async Task<IEnumerable<UserAddress>> GetAddressesByUserIdAsync(Guid userId)
        {
            return await _userDbContext.Addresses
                                         .AsNoTracking()
                                         .Where(x => x.UserId == userId)
                                         .OrderByDescending(x => x.IsDefault)
                                         .ToListAsync();
        }

        public async Task<UserAddress?> GetAddressByIdAsync(Guid id)
        {
            return await _userDbContext.Addresses.SingleOrDefaultAsync(x => x.Id == id);
        }

        public async Task<Guid> AddAddressAsync(UserAddress userAddress)
        {
            await _userDbContext.Addresses.AddAsync(userAddress);
            await _userDbContext.SaveChangesAsync();
            return userAddress.Id;
        }

        public async Task UpdateAddressAsync(UserAddress userAddress)
        {
            _userDbContext.Addresses.Update(userAddress);
            await _userDbContext.SaveChangesAsync();
        }

        public async Task DeleteAddressAsync(UserAddress userAddress)
        {
            _userDbContext.Addresses.Remove(userAddress);
            await _userDbContext.SaveChangesAsync();
        }
    }
}
