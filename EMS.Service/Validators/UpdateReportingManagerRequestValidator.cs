using EMS.Service.DTOs.Requests;
using FluentValidation;

namespace EMS.Service.Validators.User;

public class UpdateReportingManagerRequestValidator : AbstractValidator<UpdateReportingManagerRequestDto>
{
    public UpdateReportingManagerRequestValidator()
    {
        RuleFor(x => x.ReportingManagerId)
            .NotEmpty()
            .WithMessage("Reporting manager is required.");
    }
}