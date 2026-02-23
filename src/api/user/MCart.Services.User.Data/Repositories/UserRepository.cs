using MCart.Services.User.Data.AppDbContext;
using MCart.Services.User.Data.Entity;
using MCart.Services.User.Data.Interfaces;

using Microsoft.EntityFrameworkCore;

namespace MCart.Services.User.Data.Repositories
{
    public class UserRepository : IUserRepository
    {
        #region Private variables
        private readonly UserDbContext _userDbContext;
        #endregion

        #region Constructor
        public UserRepository(UserDbContext userDbContext)
        {
            _userDbContext = userDbContext;
        }
        #endregion

        #region Public methods
        public async Task<ApplicationUser?> GetUserByEmailAsync(string email)
        {
            return await _userDbContext.Users.Include(x => x.Roles).SingleOrDefaultAsync(x => x.Email.ToLower() == email.ToLower());
        }

        public async Task<ApplicationUser?> GetByIdWithRolesAsync(Guid userId)
        {
            return await _userDbContext.Users.Include(x => x.Roles).SingleOrDefaultAsync(x => x.Id == userId);
        }

        public async Task<ApplicationUser?> GetByIdAsync(Guid userId)
        {
            return await _userDbContext.Users
                                       .AsNoTracking()
                                       .SingleOrDefaultAsync(x => x.Id == userId);
        }

        public async Task<bool> IsEmailExistsAsync(string userEmail)
        {
            return await _userDbContext.Users.AnyAsync(x => x.Email.ToLower() == userEmail.ToLower());
        }

        public async Task<Guid> AddUserAsync(ApplicationUser applicationUser)
        {
            await _userDbContext.Users.AddAsync(applicationUser);
            await _userDbContext.SaveChangesAsync();
            return applicationUser.Id;
        }

        public async Task AddUserRoleAsync(UserRoleMapping userRoleMapping)
        {
            await _userDbContext.Roles.AddAsync(userRoleMapping);
            await _userDbContext.SaveChangesAsync();
        }

        public async Task UpdateUserAsync(ApplicationUser applicationUser)
        {
            _userDbContext.Users.Update(applicationUser);
            await _userDbContext.SaveChangesAsync();
        }
        #endregion
    }
}
