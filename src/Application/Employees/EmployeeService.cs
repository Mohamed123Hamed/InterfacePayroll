using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Domain.Audit;
using Domain.Employees;
using Domain.Users;
using FluentValidation;
using SharedKernel;

namespace Application.Employees;

public interface IEmployeeService
{
    Task<Result<PagedResult<EmployeeResponse>>> GetAllAsync(EmployeeQueryParameters query, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<string>>> GetDepartmentsAsync(CancellationToken cancellationToken = default);
    Task<Result<EmployeeSummaryResponse>> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<Result<EmployeeResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<AuditLogResponse>>> GetAuditLogsAsync(Guid employeeId, CancellationToken cancellationToken = default);
    Task<Result<EmployeeResponse>> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<Result<EmployeeResponse>> UpdateAsync(Guid id, UpdateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class EmployeeService(
    IEmployeeRepository employeeRepository,
    IAuditLogRepository auditLogRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser,
    IValidator<CreateEmployeeRequest> createValidator,
    IValidator<UpdateEmployeeRequest> updateValidator) : IEmployeeService
{
    private const int MaxPageSize = 100;
    private const string EmployeeEntityName = nameof(Employee);

    public async Task<Result<PagedResult<EmployeeResponse>>> GetAllAsync(
        EmployeeQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<PagedResult<EmployeeResponse>>(AuthErrors.Forbidden);
        }

        int page = query.Page < 1 ? 1 : query.Page;
        int pageSize = query.PageSize < 1 ? 10 : Math.Min(query.PageSize, MaxPageSize);

        var paged = await employeeRepository.GetPagedAsync(
            page,
            pageSize,
            query.Search,
            query.Department,
            query.Status,
            cancellationToken);

        var mapped = paged.Items.Select(EmployeeResponse.FromEntity).ToList();
        return Result.Success(new PagedResult<EmployeeResponse>(mapped, paged.Page, paged.PageSize, paged.TotalCount));
    }

    public async Task<Result<IReadOnlyList<string>>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<IReadOnlyList<string>>(AuthErrors.Forbidden);
        }

        var departments = await employeeRepository.GetDepartmentsAsync(cancellationToken);
        return Result.Success(departments);
    }

    public async Task<Result<EmployeeSummaryResponse>> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<EmployeeSummaryResponse>(AuthErrors.Forbidden);
        }

        var summary = await employeeRepository.GetSummaryAsync(cancellationToken);
        return Result.Success(summary);
    }

    public async Task<Result<EmployeeResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr && currentUser.EmployeeId != id)
        {
            return Result.Failure<EmployeeResponse>(AuthErrors.Forbidden);
        }

        var employee = await employeeRepository.GetByIdAsync(id, cancellationToken);
        if (employee is null)
        {
            return Result.Failure<EmployeeResponse>(EmployeeErrors.NotFound(id));
        }

        return Result.Success(EmployeeResponse.FromEntity(employee));
    }

    public async Task<Result<IReadOnlyList<AuditLogResponse>>> GetAuditLogsAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<IReadOnlyList<AuditLogResponse>>(AuthErrors.Forbidden);
        }

        var employee = await employeeRepository.GetByIdAsync(employeeId, cancellationToken);
        if (employee is null)
        {
            return Result.Failure<IReadOnlyList<AuditLogResponse>>(EmployeeErrors.NotFound(employeeId));
        }

        var logs = await auditLogRepository.GetByEntityAsync(EmployeeEntityName, employeeId, cancellationToken);
        IReadOnlyList<AuditLogResponse> mapped = logs.Select(AuditLogResponse.FromEntity).ToList();
        return Result.Success(mapped);
    }

    public async Task<Result<EmployeeResponse>> CreateAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<EmployeeResponse>(AuthErrors.Forbidden);
        }

        var validation = await createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result.Failure<EmployeeResponse>(ToValidationError(validation));
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await employeeRepository.ExistsByEmailAsync(normalizedEmail, null, cancellationToken))
        {
            return Result.Failure<EmployeeResponse>(EmployeeErrors.EmailNotUnique(request.Email.Trim()));
        }

        DateTime now = dateTimeProvider.UtcNow;
        var employee = Employee.Create(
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
            now);

        await employeeRepository.AddAsync(employee, cancellationToken);
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                EmployeeEntityName,
                employee.Id,
                "Created",
                ActorEmail(),
                $"Created employee '{employee.FullName}' ({employee.JobTitle}, {employee.Department}) with base salary {employee.BaseMonthlySalary:F2}.",
                now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(EmployeeResponse.FromEntity(employee));
    }

    public async Task<Result<EmployeeResponse>> UpdateAsync(
        Guid id,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<EmployeeResponse>(AuthErrors.Forbidden);
        }

        var validation = await updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return Result.Failure<EmployeeResponse>(ToValidationError(validation));
        }

        var employee = await employeeRepository.GetByIdAsync(id, cancellationToken);
        if (employee is null)
        {
            return Result.Failure<EmployeeResponse>(EmployeeErrors.NotFound(id));
        }

        string normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await employeeRepository.ExistsByEmailAsync(normalizedEmail, id, cancellationToken))
        {
            return Result.Failure<EmployeeResponse>(EmployeeErrors.EmailNotUnique(request.Email.Trim()));
        }

        string diffSummary = BuildUpdateSummary(employee, request);
        DateTime now = dateTimeProvider.UtcNow;

        employee.Update(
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
            now);

        employeeRepository.Update(employee);
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                EmployeeEntityName,
                employee.Id,
                "Updated",
                ActorEmail(),
                diffSummary,
                now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(EmployeeResponse.FromEntity(employee));
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure(AuthErrors.Forbidden);
        }

        var employee = await employeeRepository.GetByIdAsync(id, cancellationToken);
        if (employee is null)
        {
            return Result.Failure(EmployeeErrors.NotFound(id));
        }

        employeeRepository.Remove(employee);
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                EmployeeEntityName,
                employee.Id,
                "Deleted",
                ActorEmail(),
                $"Deleted employee '{employee.FullName}' ({employee.Email}).",
                dateTimeProvider.UtcNow),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private string ActorEmail() => currentUser.Email ?? "system";

    private static string BuildUpdateSummary(Employee existing, UpdateEmployeeRequest updated)
    {
        var changes = new List<string>();
        if (!string.Equals(existing.FullName, updated.FullName.Trim(), StringComparison.Ordinal))
            changes.Add($"Name: '{existing.FullName}' -> '{updated.FullName.Trim()}'");
        if (!string.Equals(existing.Email, updated.Email.Trim().ToLowerInvariant(), StringComparison.Ordinal))
            changes.Add($"Email: '{existing.Email}' -> '{updated.Email.Trim().ToLowerInvariant()}'");
        if (!string.Equals(existing.JobTitle, updated.JobTitle.Trim(), StringComparison.Ordinal))
            changes.Add($"Job Title: '{existing.JobTitle}' -> '{updated.JobTitle.Trim()}'");
        if (!string.Equals(existing.Department, updated.Department.Trim(), StringComparison.Ordinal))
            changes.Add($"Department: '{existing.Department}' -> '{updated.Department.Trim()}'");
        if (existing.Status != updated.Status)
            changes.Add($"Status: {existing.Status} -> {updated.Status}");
        if (existing.BaseMonthlySalary != updated.BaseMonthlySalary)
            changes.Add($"Base Salary: {existing.BaseMonthlySalary:F2} -> {updated.BaseMonthlySalary:F2}");
        if (existing.TransportAllowance != updated.TransportAllowance)
            changes.Add($"Transport Allowance: {existing.TransportAllowance:F2} -> {updated.TransportAllowance:F2}");
        if (existing.HousingAllowance != updated.HousingAllowance)
            changes.Add($"Housing Allowance: {existing.HousingAllowance:F2} -> {updated.HousingAllowance:F2}");
        if (existing.OtherDeductions != updated.OtherDeductions)
            changes.Add($"Other Deductions: {existing.OtherDeductions:F2} -> {updated.OtherDeductions:F2}");
        if (existing.HireDate != updated.HireDate)
            changes.Add($"Hire Date: {existing.HireDate:yyyy-MM-dd} -> {updated.HireDate:yyyy-MM-dd}");

        return changes.Count > 0 ? string.Join("; ", changes) : "Updated employee record (no field values changed).";
    }

    private static ValidationError ToValidationError(FluentValidation.Results.ValidationResult result) =>
        new(result.Errors
            .Select(e => Error.Validation(e.PropertyName, e.ErrorMessage))
            .ToArray());
}
