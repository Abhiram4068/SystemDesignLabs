using EMS.Service.DTOs.Requests;
using FluentValidation;

namespace EMS.Service.Validators.User;

public class SoftDeleteUserRequestValidator : AbstractValidator<SoftDeleteUserRequestDto>
{
    public SoftDeleteUserRequestValidator()
    {
        RuleFor(x => x.Delete)
            .NotNull()
            .WithMessage("Delete status is required.");
    }
}