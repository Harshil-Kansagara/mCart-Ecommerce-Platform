using System;
using System.Collections.Generic;
using System.Text;

using MCart.Services.User.Data.Entity;

namespace MCart.Services.User.Data.Interfaces
{
    public interface IUserSessionRepository
    {
        Task AddUserSessionAsync(UserSession userSession);

        Task DeleteUserSessionAsync(UserSession userSession);

        Task<UserSession?> GetSessionByTokenHashAsync(string tokenHash);
    }
}
