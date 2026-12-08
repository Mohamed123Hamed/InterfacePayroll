using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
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
    Task<Result<EmployeeResponse>> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<Result<EmployeeResponse>> UpdateAsync(Guid id, UpdateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class EmployeeService(
    IEmployeeRepository employeeRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser,
    IValidator<CreateEmployeeRequest> createValidator,
    IValidator<UpdateEmployeeRequest> updateValidator) : IEmployeeService
{
    private const int MaxPageSize = 100;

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
            dateTimeProvider.UtcNow);

        await employeeRepository.AddAsync(employee, cancellationToken);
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
            dateTimeProvider.UtcNow);

        employeeRepository.Update(employee);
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
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static ValidationError ToValidationError(FluentValidation.Results.ValidationResult result) =>
        new(result.Errors
            .Select(e => Error.Validation(e.PropertyName, e.ErrorMessage))
            .ToArray());
}
