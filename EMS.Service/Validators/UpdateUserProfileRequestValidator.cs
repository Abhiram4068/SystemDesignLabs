using EMS.Service.DTOs.Requests;
using FluentValidation;

namespace EMS.Service.Validators;

public class UpdateUserProfileRequestValidator : AbstractValidator<UpdateUserProfileRequestDto>
{
    public UpdateUserProfileRequestValidator()
    {
        RuleFor(x => x.FirstName)
            .MaximumLength(50)
            .WithMessage("First name cannot exceed 50 characters.")
            .Matches(@"^[A-Za-z]+(?:\s[A-Za-z]+)*$")
            .WithMessage("First name can only contain letters and single spaces.")
            .When(x => !string.IsNullOrWhiteSpace(x.FirstName));

        RuleFor(x => x.LastName)
            .MaximumLength(50)
            .WithMessage("Last name cannot exceed 50 characters.")
            .Matches(@"^[A-Za-z]+(?:\s[A-Za-z]+)*$")
            .WithMessage("Last name can only contain letters and single spaces.")
            .When(x => !string.IsNullOrWhiteSpace(x.LastName));

        RuleFor(x => x.PhoneNumber)
            .Matches(@"^[6-9]\d{9}$")
            .WithMessage("Phone number must be a valid 10-digit Indian mobile number.")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));
    }
}
