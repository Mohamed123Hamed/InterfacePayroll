using Domain.Audit;
using Domain.Employees;
using Domain.Settings;
using Domain.Users;
using SharedKernel;

namespace Application.Abstractions.Data;

/// <summary>
/// Generic repository contract providing standard CRUD primitives across domain entities.
/// </summary>
public interface IRepository<TEntity>
    where TEntity : Entity
{
    Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TEntity?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);
    void Update(TEntity entity);
    void Remove(TEntity entity);
}

public interface IAuditLogRepository : IRepository<AuditLog>
{
    Task<IReadOnlyList<AuditLog>> GetByEntityAsync(
        string entityName,
        Guid entityId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<AuditLog>> GetPagedAsync(
        int page,
        int pageSize,
        string? entityName = null,
        string? action = null,
        string? search = null,
        CancellationToken cancellationToken = default);
}

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<bool> ExistsByEmailAsync(string normalizedEmail, Guid? excludeEmployeeId = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeAsync(string normalizedCode, Guid? excludeEmployeeId = null, CancellationToken cancellationToken = default);
    Task<PagedResult<Employee>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        string? department,
        EmployeeStatus? status,
        decimal? minSalary = null,
        decimal? maxSalary = null,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetDepartmentsAsync(CancellationToken cancellationToken = default);
    Task<Application.Employees.EmployeeSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default);
}

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string normalizedEmail, Guid? excludeUserId = null, CancellationToken cancellationToken = default);
    Task<PagedResult<User>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        string? role,
        CancellationToken cancellationToken = default);
}

public interface IRoleRepository : IRepository<Role>
{
    Task<bool> ExistsByNameAsync(string name, Guid? excludeRoleId = null, CancellationToken cancellationToken = default);
}

public interface ISystemSettingRepository
{
    Task<SystemSetting> GetOrCreateAsync(CancellationToken cancellationToken = default);
    void Update(SystemSetting setting);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
