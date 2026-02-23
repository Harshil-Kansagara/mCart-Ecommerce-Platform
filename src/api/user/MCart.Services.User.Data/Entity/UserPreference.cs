namespace MCart.Services.User.Data.Entity
{
    public class UserPreference
    {
        public Guid UserId { get; set; }

        public bool MarketingEmail { get; set; }

        public bool TransactionalSms { get; set; }

        public bool PushNotification { get; set; }

        public DateTime UpdatedAt { get; set; }

        public virtual ApplicationUser User { get; set; } = null!;
    }
}
