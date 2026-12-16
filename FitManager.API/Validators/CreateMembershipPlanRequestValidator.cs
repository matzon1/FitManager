using FitManager.API.DTOs;
using FluentValidation;

namespace FitManager.API.Validators
{
    public class CreateMembershipPlanRequestValidator : AbstractValidator<CreateMembershipPlanRequest>
    {
        public CreateMembershipPlanRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty()
                .MaximumLength(100);

            RuleFor(x => x.Description)
                .MaximumLength(200);

            RuleFor(x => x.Price)
                .GreaterThan(0);

            RuleFor(x => x.DurationMonths)
                .InclusiveBetween(1, 24);
        }
    }
}
