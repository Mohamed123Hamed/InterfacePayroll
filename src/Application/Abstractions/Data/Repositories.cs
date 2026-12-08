using Domain.Audit;
using Domain.Employees;
using SharedKernel;

namespace Application.Abstractions.Data;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog log, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditLog>> GetByEntityAsync(
        string entityName,
        Guid entityId,
        CancellationToken cancellationToken = default);
}

public interface IEmployeeRepository
{
    Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string normalizedEmail, Guid? excludeEmployeeId = null, CancellationToken cancellationToken = default);
    Task<PagedResult<Employee>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        string? department,
        EmployeeStatus? status,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetDepartmentsAsync(CancellationToken cancellationToken = default);
    Task<Application.Employees.EmployeeSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Employee employee, CancellationToken cancellationToken = default);
    void Update(Employee employee);
    void Remove(Employee employee);
}

public interface IUserRepository
{
    Task<Domain.Users.User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
