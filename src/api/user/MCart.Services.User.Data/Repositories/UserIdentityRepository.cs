using MCart.Services.User.Data.AppDbContext;
using MCart.Services.User.Data.Entity;
using MCart.Services.User.Data.Interfaces;
using MCart.Services.User.Shared.Enums;

using Microsoft.EntityFrameworkCore;

namespace MCart.Services.User.Data.Repositories
{
    public class UserIdentityRepository : IUserIdentityRepository
    {
        #region Private variables
        private readonly UserDbContext _userDbContext;
        #endregion

        #region Constructor
        public UserIdentityRepository(UserDbContext userDbContext)
        {
            _userDbContext = userDbContext;
        }
        #endregion

        #region Public methods
        public async Task LinkExternalIdentityAsync(UserIdentity userIdentity)
        {
            await _userDbContext.Identities.AddAsync(userIdentity);
            await _userDbContext.SaveChangesAsync();
        }

        public async Task<UserIdentity?> GetExternalIdentityAsync(AuthProvider authProvider, string externalId)
        {
            return await _userDbContext.Identities.SingleOrDefaultAsync(x => x.AuthProvider == authProvider 
                                                                        && x.AuthProviderId == externalId); 
        }
        #endregion
    }
}
