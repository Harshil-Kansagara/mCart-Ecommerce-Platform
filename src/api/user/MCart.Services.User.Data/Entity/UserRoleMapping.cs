using MCart.Services.User.Shared.Enums;

namespace MCart.Services.User.Data.Entity
{
    public class UserRoleMapping
    {
        public Guid UserId { get; set; }

        public ApplicationRole ApplicationRole { get; set; }

        public virtual ApplicationUser User { get; set; } = null!;
    }
}
