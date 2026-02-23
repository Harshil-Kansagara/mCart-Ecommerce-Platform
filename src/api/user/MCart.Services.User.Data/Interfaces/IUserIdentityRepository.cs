using MCart.Services.User.Data.Entity;
using MCart.Services.User.Shared.Enums;

namespace MCart.Services.User.Data.Interfaces
{
    public interface IUserIdentityRepository
    {
        Task LinkExternalIdentityAsync(UserIdentity userIdentity);

        Task<UserIdentity?> GetExternalIdentityAsync(AuthProvider authProvider, 
                                                    string externalId);
    }
}
