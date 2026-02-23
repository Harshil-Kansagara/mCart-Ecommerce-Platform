using MCart.Services.User.Data.Entity;

namespace MCart.Services.User.Data.Interfaces
{
    public interface IUserRepository
    {
        Task<ApplicationUser?> GetUserByEmailAsync(string email);

        Task<ApplicationUser?> GetByIdWithRolesAsync(Guid userId);

        Task<ApplicationUser?> GetByIdAsync(Guid userId);

        Task<bool> IsEmailExistsAsync(string email);

        Task<Guid> AddUserAsync(ApplicationUser user);

        Task AddUserRoleAsync(UserRoleMapping userRoleMapping);

        Task UpdateUserAsync(ApplicationUser user);
    }
}
