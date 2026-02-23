using FluentValidation;

using MCart.Services.User.DTOs.Request;

namespace MCart.Services.User.Utils.Validators
{
    public class UpdateUserProfileRequestValidator : AbstractValidator<UpdateProfileRequestDto>
    {
        public UpdateUserProfileRequestValidator()
        {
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
