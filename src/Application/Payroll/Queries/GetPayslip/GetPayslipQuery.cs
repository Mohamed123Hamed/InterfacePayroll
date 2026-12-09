using Application.Abstractions.Messaging;
using Domain.Payroll;

namespace Application.Payroll.Queries.GetPayslip;

public sealed record GetPayslipQuery(Guid EmployeeId, string Month) : IQuery<Payslip>;
