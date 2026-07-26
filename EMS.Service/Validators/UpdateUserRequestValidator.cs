using EMS.Service.DTOs.Requests;
using FluentValidation;

namespace EMS.Service.Validators;

public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequestDto>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.FirstName)
            .MaximumLength(50)
            .WithMessage("First name cannot exceed 50 characters.")
            .Matches(@"^[A-Za-z]+(?:\s[A-Za-z]+)*$")
            .WithMessage("First name can only contain letters and single spaces.")
            .When(x => !string.IsNullOrWhiteSpace(x.FirstName)); ;

        RuleFor(x => x.LastName)
            .MaximumLength(50)
            .WithMessage("Last name cannot exceed 50 characters.")
            .Matches(@"^[A-Za-z]+(?:\s[A-Za-z]+)*$")
            .WithMessage("Last name can only contain letters and single spaces.")
            .When(x => !string.IsNullOrWhiteSpace(x.LastName)); ;

        RuleFor(x => x.Email)
            .MaximumLength(100)
            .WithMessage("Email cannot exceed 100 characters.")
            .Matches(@"^[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)+$")
            .WithMessage("Please enter a valid email address.")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.PhoneNumber)
            .Matches(@"^\d{10}$")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber))
            .WithMessage("Phone number must contain exactly 10 digits.");
    }
}
