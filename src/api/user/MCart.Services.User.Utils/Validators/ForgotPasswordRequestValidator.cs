using FluentValidation;

using MCart.Services.User.DTOs.Request;

using Microsoft.AspNetCore.Identity.Data;

namespace MCart.Services.User.Utils.Validators
{
    public class LoginRequestValidator : AbstractValidator<LoginRequestDto>
    {
        public LoginRequestValidator()
        {
            RuleFor(x => x.Email)
              .NotEmpty().WithMessage("Email is required.")
              .EmailAddress().WithMessage("A valid email format is required (abc@xyz.com).");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required");
        }
    }
}
