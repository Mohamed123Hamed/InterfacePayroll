using Application.Abstractions.Messaging;

namespace Application.Roles;

public sealed record DeleteRoleCommand(Guid Id) : ICommand;
