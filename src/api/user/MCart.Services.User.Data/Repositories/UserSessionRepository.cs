using MCart.Services.User.Data.AppDbContext;
using MCart.Services.User.Data.Entity;
using MCart.Services.User.Data.Interfaces;

using Microsoft.EntityFrameworkCore;

namespace MCart.Services.User.Data.Repositories
{
    public class UserSessionRepository : IUserSessionRepository
    {
        private readonly UserDbContext _userDbContext;

        public UserSessionRepository(UserDbContext userDbContext)
        {
            _userDbContext = userDbContext;
        }

        public async Task AddUserSessionAsync(UserSession userSession)
        {
            await _userDbContext.Sessions.AddAsync(userSession);
            await _userDbContext.SaveChangesAsync();
        }

        public async Task DeleteUserSessionAsync(UserSession userSession)
        {
            _userDbContext.Sessions.Remove(userSession);
            await _userDbContext.SaveChangesAsync();
        }

        public async Task<UserSession?> GetSessionByTokenHashAsync(string tokenHash)
        {
            return await _userDbContext.Sessions.SingleOrDefaultAsync(x => x.RefreshTokenHash == tokenHash);
        }
    }
}
