using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Employees;
using Domain.Payroll;
using Domain.Users;
using SharedKernel;

namespace Application.Payroll.Queries.GetPayslip;

public sealed record GetPayslipQuery(Guid EmployeeId, string Month) : IQuery<Payslip>;

public sealed class GetPayslipQueryHandler(
    IEmployeeRepository employeeRepository,
    IPayrollCalculator payrollCalculator,
    IPayrollConfigurationProvider configurationProvider,
    ICurrentUser currentUser) : IQueryHandler<GetPayslipQuery, Payslip>
{
    public async Task<Result<Payslip>> Handle(GetPayslipQuery query, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr && currentUser.EmployeeId != query.EmployeeId)
        {
            return Result.Failure<Payslip>(AuthErrors.Forbidden);
        }

        var employee = await employeeRepository.GetByIdReadOnlyAsync(query.EmployeeId, cancellationToken);
        if (employee is null)
        {
            return Result.Failure<Payslip>(EmployeeErrors.NotFound(query.EmployeeId));
        }

        var configuration = configurationProvider.GetConfiguration();
        return payrollCalculator.Calculate(employee, query.Month, configuration);
    }
}
