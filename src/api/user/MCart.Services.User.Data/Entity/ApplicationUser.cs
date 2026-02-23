using MCart.Services.User.Shared.Enums;

namespace MCart.Services.User.Data.Entity
{
    public class ApplicationUser
    {
        public Guid Id { get; set; }
        public string Email { get; set; } = null!;

        public string PasswordHash { get; set; } = null!;

        public string FirstName { get; set; } = null!;

        public string LastName { get; set; } = null!;

        public string? PhoneNumber { get; set; }

        public Gender Gender { get; set; }

        public UserStatus Status { get; set; } = UserStatus.Active;

        public bool IsVerified { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime TokenValidAfter { get; set; } = DateTime.UtcNow;

        public virtual ICollection<UserRoleMapping> Roles { get; set; } = new List<UserRoleMapping>();

        public virtual UserPreference UserPreference { get; set; } = null!;

        public virtual ICollection<UserIdentity> Identities { get; set; } = new List<UserIdentity>();

        public virtual ICollection<UserAddress> Addresses { get; set; } = new List<UserAddress>();

        public virtual ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();
    }
}
