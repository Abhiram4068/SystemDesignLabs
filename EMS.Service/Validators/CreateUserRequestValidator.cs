using EMS.Repository.Enums;
using EMS.Service.DTOs.Requests;
using FluentValidation;

namespace EMS.Service.Validators;

public class CreateUserRequestValidator : AbstractValidator<CreateUserRequestDto>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .WithMessage("First name is required.")
            .MaximumLength(50)
            .WithMessage("First name cannot exceed 50 characters.")
            .Matches(@"^[A-Za-z]+(?:\s[A-Za-z]+)*$")
            .WithMessage("First name can only contain letters and single spaces.");

        RuleFor(x => x.LastName)
            .NotEmpty()
            .WithMessage("Last name is required.")
            .MaximumLength(50)
            .WithMessage("Last name cannot exceed 50 characters.")
            .Matches(@"^[A-Za-z]+(?:\s[A-Za-z]+)*$")
            .WithMessage("Last name can only contain letters and single spaces.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Email is required.")
            .MaximumLength(100)
            .WithMessage("Email cannot exceed 100 characters.")
            .Matches(@"^[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)+$")
            .WithMessage("Please enter a valid email address.");

        RuleFor(x => x.Role)
             .NotEmpty()
            .WithMessage("Role is required.")
            .IsInEnum()
            .WithMessage("Please enter a valid role.");

        RuleFor(x => x.PhoneNumber)
            .Matches(@"^[6-9]\d{9}$")
            .WithMessage("Phone number must be a valid 10-digit Indian mobile number.")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));

        RuleFor(x => x.DateOfJoining)
            .NotEmpty()
            .WithMessage("Date of joining is required.")
            .LessThanOrEqualTo(DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("Date of joining cannot be in the future.");

        // Employees must have a reporting manager
        RuleFor(x => x.ReportingManagerId)
            .NotNull()
            .WithMessage("Reporting manager is required for employees.")
            .When(x => x.Role == UserRoles.Employee);

        // Admins cannot have a reporting manager
        RuleFor(x => x.ReportingManagerId)
            .Null()
            .WithMessage("Only employees can have a reporting manager.")
            .When(x => x.Role == UserRoles.Admin || x.Role == UserRoles.Manager);
    }
}