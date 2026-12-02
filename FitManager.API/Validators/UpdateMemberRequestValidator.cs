using FitManager.API.DTOs;
using FitManager.API.Models;
using FluentValidation;

namespace FitManager.API.Validators;

public class UpdateMemberRequestValidator : AbstractValidator<UpdateMemberRequest>
{
    public UpdateMemberRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(100);
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(30);
        RuleFor(x => x.DateOfBirth)
            .GreaterThan(new DateTime(1900, 1, 1))
            .LessThan(_ => DateTime.UtcNow);
        RuleFor(x => x.Status)
             .IsInEnum()
             .NotEqual(MemberStatus.Expired)
             .WithMessage("Status 'Expired' is calculated from the membership. Use Active, Frozen or Cancelled.");
    }
}