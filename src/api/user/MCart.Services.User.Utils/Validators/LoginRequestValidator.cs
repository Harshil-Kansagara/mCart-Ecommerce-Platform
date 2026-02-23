using FluentValidation;

using MCart.Services.User.DTOs.Request;

namespace MCart.Services.User.Utils.Validators
{
    public class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequestDto>
    {
        public ForgotPasswordRequestValidator()
        {
            RuleFor(x => x.Email)
              .NotEmpty().WithMessage("Email is required.")
              .EmailAddress().WithMessage("A valid email format is required (abc@xyz.com).");
        }
    }
}
