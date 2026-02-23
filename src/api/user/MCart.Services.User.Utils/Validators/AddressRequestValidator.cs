using FluentValidation;

using MCart.Services.User.DTOs.Request;

namespace MCart.Services.User.Utils.Validators
{
    public class AddressRequestValidator : AbstractValidator<AddressRequestDto>
    {
        public AddressRequestValidator()
        {
            // 1. Label Validation (SRS Section 6.14: "Label the address")
            RuleFor(x => x.Label)
                .IsInEnum()
                .WithMessage("Please select a valid address label (Home or Office).");

            // 2. Street Address
            RuleFor(x => x.AddressLine1)
                .NotEmpty().WithMessage("Address Line 1 is required.")
                .MaximumLength(100).WithMessage("Address is too long.");

            RuleFor(x => x.AddressLine2)
                .MaximumLength(100).WithMessage("Address Line 2 is too long.");

            // 3. Geographic Details
            RuleFor(x => x.City)
                .NotEmpty().WithMessage("City is required.")
                .MaximumLength(50);

            RuleFor(x => x.State)
                .NotEmpty().WithMessage("State/Province is required.")
                .MaximumLength(50);

            // 4. Postal Code (Industrial Standard: Pattern Matching)
            // This regex supports most international alphanumeric postal codes
            RuleFor(x => x.PostalCode)
                .NotEmpty().WithMessage("Postal code is required.")
                .Matches(@"^[a-zA-Z0-9\s-]{3,10}$")
                .WithMessage("Invalid postal code format.");

            // 5. Country (Standardization)
            RuleFor(x => x.Country)
                .NotEmpty().WithMessage("Country is required.")
                .MinimumLength(2).WithMessage("Please use full country name or ISO code.");

            // 6. Business Rule: Default Flag
            // No specific validation needed for bool, but we ensure it is provided
            RuleFor(x => x.IsDefault).NotNull();
        }
    }
}
