using Application.Abstractions.Messaging;

namespace Application.Users;

public sealed record CreateUserCommand(
    string FullName,
    string Email,
    string Password,
    string Role,
    Guid? EmployeeId = null) : ICommand<UserResponse>;
