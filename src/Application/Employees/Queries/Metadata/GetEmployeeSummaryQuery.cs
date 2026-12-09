using Application.Abstractions.Messaging;

namespace Application.Employees.Queries.Metadata;

public sealed record GetEmployeeSummaryQuery : IQuery<EmployeeSummaryResponse>;
