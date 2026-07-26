using EMS.Service.DTOs.Requests;
using FluentValidation;

namespace EMS.Service.Validators;

public class UpdateUserStatusRequestValidator : AbstractValidator<UpdateUserStatusRequestDto>
{
    public UpdateUserStatusRequestValidator()
    {
        RuleFor(x => x.IsActive)
            .NotNull()
            .WithMessage("IsActive is required. Provide true to enable or false to disable.");
    }
}
