using Application.Abstractions.Messaging;

namespace Application.Users;

public sealed record AssignUserRoleCommand(Guid Id, string? Role) : ICommand<UserResponse>;
