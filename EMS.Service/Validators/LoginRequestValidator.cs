using EMS.Service.DTOs.Requests;
using FluentValidation;

namespace EMS.Service.Validators;

//Whenever a LoginRequestDto needs to be validated, use these rules.
public class LoginRequestValidator : AbstractValidator<LoginRequestDto>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Email is required.")
            .EmailAddress()
            .WithMessage("Invalid email format.");

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithMessage("Password is required.");
    }
}