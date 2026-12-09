using Application.Abstractions.Messaging;

namespace Application.Employees.Commands.DeleteEmployee;

public sealed record DeleteEmployeeCommand(Guid Id) : ICommand;
