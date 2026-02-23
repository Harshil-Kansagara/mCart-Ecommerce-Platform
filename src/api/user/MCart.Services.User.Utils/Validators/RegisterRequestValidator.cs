using FluentValidation;

using MCart.Services.User.DTOs.Request;

namespace MCart.Services.User.Utils.Validators
{
    public class RegisterRequestValidator : AbstractValidator<RegisterRequestDto>
    {
        public RegisterRequestValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("A valid email format is required (abc@xyz.com).");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required")
                .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
                .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
                .Matches(@"[0-9]").WithMessage("Password must contain at least one number.");

            RuleFor(x => x.FirstName).NotEmpty().MaximumLength(50);
            RuleFor(x => x.LastName).NotEmpty().MaximumLength(50);

            RuleFor(x => x.Phone)
                .NotEmpty()
                .Matches(@"^\+?[1-9]\d{1,14}$").WithMessage("Phone number must be in international format (e.g. +91...)");

            // Industrial Standard: Validating the Enum we created earlier
            RuleFor(x => x.Gender)
                .IsInEnum().WithMessage("Please select a valid gender option.");
        }
    }
}
