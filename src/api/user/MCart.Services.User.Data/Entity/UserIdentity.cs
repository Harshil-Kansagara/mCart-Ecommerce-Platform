using MCart.Services.User.Shared.Enums;

namespace MCart.Services.User.Data.Entity
{
    public class UserIdentity
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }

        public AuthProvider AuthProvider { get; set; }

        public string AuthProviderId { get; set; } = null!;

        public DateTime CreatedAt { get; set; }

        public virtual ApplicationUser User { get; set; } = null!;
    }
}
