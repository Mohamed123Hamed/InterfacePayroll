using FluentValidation;

namespace Application.Users;

public sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Role).MaximumLength(50);
        RuleFor(x => x.NewPassword)
            .MinimumLength(6)
            .When(x => !string.IsNullOrWhiteSpace(x.NewPassword))
            .WithMessage("New password must be at least 6 characters.");
    }
}
