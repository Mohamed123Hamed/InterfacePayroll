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
    [ProducesResponseType(typeof(PagedResult<EmployeeResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] EmployeeQueryParameters query, CancellationToken cancellationToken)
    {
        var result = await GetQueryHandler<GetEmployeesQuery, PagedResult<EmployeeResponse>>()
            .Handle(
                new GetEmployeesQuery(
                    query.Page,
                    query.PageSize,
                    query.Search,
                    query.Department,
                    query.Status,
                    query.MinSalary,
                    query.MaxSalary,
                    query.SortBy,
                    query.SortDir),
                cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpGet("departments")]
    [Authorize(Roles = UserRoles.HR)]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDepartments(CancellationToken cancellationToken)
    {
        var result = await GetQueryHandler<GetDepartmentsQuery, IReadOnlyList<string>>()
            .Handle(new GetDepartmentsQuery(), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpGet("summary")]
    [Authorize(Roles = UserRoles.HR)]
    [ProducesResponseType(typeof(EmployeeSummaryResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var result = await GetQueryHandler<GetEmployeeSummaryQuery, EmployeeSummaryResponse>()
            .Handle(new GetEmployeeSummaryQuery(), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EmployeeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await GetQueryHandler<GetEmployeeByIdQuery, EmployeeResponse>()
            .Handle(new GetEmployeeByIdQuery(id), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpGet("{id:guid}/audit-logs")]
    [Authorize(Roles = UserRoles.HR)]
    [ProducesResponseType(typeof(IReadOnlyList<AuditLogResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAuditLogs(Guid id, CancellationToken cancellationToken)
    {
        var result = await GetQueryHandler<GetEmployeeAuditLogsQuery, IReadOnlyList<AuditLogResponse>>()
            .Handle(new GetEmployeeAuditLogsQuery(id), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.HR)]
    [ProducesResponseType(typeof(EmployeeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateEmployeeCommand(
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
            request.Code);

        var result = await GetCommandHandler<CreateEmployeeCommand, EmployeeResponse>()
            .Handle(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value)
            : CustomResults.Problem(result, HttpContext);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = UserRoles.HR)]
    [ProducesResponseType(typeof(EmployeeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateEmployeeCommand(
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
            request.Code);

        var result = await GetCommandHandler<UpdateEmployeeCommand, EmployeeResponse>()
            .Handle(command, cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = UserRoles.HR)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await GetCommandHandler<DeleteEmployeeCommand>()
            .Handle(new DeleteEmployeeCommand(id), cancellationToken);

        return result.IsSuccess ? NoContent() : CustomResults.Problem(result, HttpContext);
    }

    [HttpGet("{id:guid}/payslip")]
    [ProducesResponseType(typeof(Payslip), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GetPayslip(
        Guid id,
        [FromQuery] string month,
        CancellationToken cancellationToken)
    {
        var result = await GetQueryHandler<GetPayslipQuery, Payslip>()
            .Handle(new GetPayslipQuery(id, month), cancellationToken);

        return result.IsSuccess ? Ok(result.Value) : CustomResults.Problem(result, HttpContext);
    }
}
