using FluentValidation;

namespace Application.Users;

public sealed class AssignUserRoleCommandValidator : AbstractValidator<AssignUserRoleCommand>
{
    public AssignUserRoleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("User ID is required.");
        RuleFor(x => x.Role).MaximumLength(50).When(x => !string.IsNullOrWhiteSpace(x.Role));
    }
}
