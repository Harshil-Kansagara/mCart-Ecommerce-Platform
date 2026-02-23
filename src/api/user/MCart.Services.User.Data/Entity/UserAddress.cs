using MCart.Services.User.Shared.Enums;

namespace MCart.Services.User.Data.Entity
{
    public class UserAddress
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }

        public AddressLabel AddressLabel { get; set; } = AddressLabel.Home;

        public string AddressLine1 { get; set; } = null!;

        public string? AddressLine2 { get; set; } = null;

        public string City { get; set; } = null!;

        public string State { get; set; } = null!;

        public string PostalCode { get; set; } = null!;

        public string Country { get; set; } = null!;

        public bool IsDefault { get; set; }

        public virtual ApplicationUser User { get; set; } = null!;
    }
}
