using Application.Employees;
using Application.Employees.Commands.CreateEmployee;
using Application.Employees.Commands.DeleteEmployee;
using Application.Employees.Commands.UpdateEmployee;
using Application.Employees.Queries.GetEmployeeById;
using Application.Employees.Queries.GetEmployees;
using Application.Employees.Queries.Metadata;
using Application.Payroll.Queries.GetPayslip;
using Domain.Payroll;
using Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedKernel;
using Web.Api.Extensions;

namespace Web.Api.Controllers;

[Route("api/employees")]
[Authorize]
public sealed class EmployeesController(IServiceProvider serviceProvider) : BaseController(serviceProvider)
{
    [HttpGet]
    [Authorize(Roles = UserRoles.HR)]
    public async Task<IActionResult> GetAll([FromQuery] GetEmployeesQuery query, CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetEmployeesQuery, PagedResult<EmployeeResponse>>().Handle(query, cancellationToken));

    [HttpGet("departments")]
    [Authorize(Roles = UserRoles.HR)]
    public async Task<IActionResult> GetDepartments(CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetDepartmentsQuery, IReadOnlyList<string>>().Handle(new GetDepartmentsQuery(), cancellationToken));

    [HttpGet("summary")]
    [Authorize(Roles = UserRoles.HR)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetEmployeeSummaryQuery, EmployeeSummaryResponse>().Handle(new GetEmployeeSummaryQuery(), cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetEmployeeByIdQuery, EmployeeResponse>().Handle(new GetEmployeeByIdQuery(id), cancellationToken));

    [HttpGet("{id:guid}/audit-logs")]
    [Authorize(Roles = UserRoles.HR)]
    public async Task<IActionResult> GetAuditLogs(Guid id, CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetEmployeeAuditLogsQuery, IReadOnlyList<AuditLogResponse>>().Handle(new GetEmployeeAuditLogsQuery(id), cancellationToken));

    [HttpPost]
    [Authorize(Roles = UserRoles.HR)]
    public async Task<IActionResult> Create([FromBody] CreateEmployeeCommand command, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<CreateEmployeeCommand, EmployeeResponse>().Handle(command, cancellationToken);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : CustomResults.Problem(result, HttpContext);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = UserRoles.HR)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEmployeeRequest request, CancellationToken cancellationToken) =>
        Match(await GetCommandHandler<UpdateEmployeeCommand, EmployeeResponse>()
            .Handle(
                new UpdateEmployeeCommand(
                    id,
                    request.FullName,
                    request.Email,
                    request.JobTitle,
                    request.Department,
                    request.HireDate,
                    request.BaseMonthlySalary,
                    request.Status,
                    request.TransportAllowance,
                    request.HousingAllowance,
                    request.OtherDeductions,
                    request.Code),
                cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = UserRoles.HR)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        MatchNoContent(await GetCommandHandler<DeleteEmployeeCommand>().Handle(new DeleteEmployeeCommand(id), cancellationToken));

    [HttpGet("{id:guid}/payslip")]
    public async Task<IActionResult> GetPayslip(Guid id, [FromQuery] string month, CancellationToken cancellationToken) =>
        Match(await GetQueryHandler<GetPayslipQuery, Payslip>().Handle(new GetPayslipQuery(id, month), cancellationToken));
}
