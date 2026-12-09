using Application.Abstractions.Messaging;

namespace Application.Users;

public sealed record UpdateUserCommand(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    string? NewPassword = null,
    Guid? EmployeeId = null) : ICommand<UserResponse>;
