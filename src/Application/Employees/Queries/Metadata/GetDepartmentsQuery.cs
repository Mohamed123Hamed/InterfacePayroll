using Application.Abstractions.Messaging;

namespace Application.Employees.Queries.Metadata;

public sealed record GetDepartmentsQuery : IQuery<IReadOnlyList<string>>;
