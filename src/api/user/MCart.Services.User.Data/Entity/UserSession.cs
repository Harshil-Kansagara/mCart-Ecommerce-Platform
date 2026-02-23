namespace MCart.Services.User.Data.Entity
{
    public class UserSession
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }

        public string RefreshTokenHash { get; set; } = null!;

        public string? DeviceInfo { get; set; }

        public bool IsPersistent { get; set; } = false;

        public DateTime ExpiresAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public virtual ApplicationUser User { get; set; } = null!;
    }
}
