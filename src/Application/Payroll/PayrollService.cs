using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Domain.Employees;
using Domain.Payroll;
using Domain.Users;
using SharedKernel;

namespace Application.Payroll;

public interface IPayrollService
{
    Task<Result<Payslip>> GetPayslipAsync(Guid employeeId, string month, CancellationToken cancellationToken = default);
}

public sealed class PayrollService(
    IEmployeeRepository employeeRepository,
    IPayrollCalculator payrollCalculator,
    IPayrollConfigurationProvider configurationProvider,
    ICurrentUser currentUser) : IPayrollService
{
    public async Task<Result<Payslip>> GetPayslipAsync(
        Guid employeeId,
        string month,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr && currentUser.EmployeeId != employeeId)
        {
            return Result.Failure<Payslip>(AuthErrors.Forbidden);
        }

        var employee = await employeeRepository.GetByIdAsync(employeeId, cancellationToken);
        if (employee is null)
        {
            return Result.Failure<Payslip>(EmployeeErrors.NotFound(employeeId));
        }

        var configuration = configurationProvider.GetConfiguration();
        return payrollCalculator.Calculate(employee, month, configuration);
    }
}
