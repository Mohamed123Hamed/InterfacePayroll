using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Domain.Audit;
using Domain.Employees;
using Domain.Payroll;
using Domain.Settings;
using Domain.Users;
using SharedKernel;

namespace UnitTests.Fakes;

internal sealed class FakeSystemSettingRepository : ISystemSettingRepository
{
    public SystemSetting Setting { get; set; } = SystemSetting.CreateDefault(1, new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));

    public Task<SystemSetting> GetOrCreateAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Setting);

    public void Update(SystemSetting setting) => Setting = setting;
}

internal sealed class InMemoryAuditLogRepository : IAuditLogRepository
{
    public List<AuditLog> Logs { get; } = [];

    public Task<AuditLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Logs.FirstOrDefault(l => l.Id == id));

    public Task<AuditLog?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<AuditLog>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AuditLog>>(Logs.ToList());

    public Task AddAsync(AuditLog log, CancellationToken cancellationToken = default)
    {
        Logs.Add(log);
        return Task.CompletedTask;
    }

    public void Update(AuditLog entity) { }
    public void Remove(AuditLog entity) => Logs.Remove(entity);

    public Task<IReadOnlyList<AuditLog>> GetByEntityAsync(
        string entityName,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AuditLog> result = Logs
            .Where(l => string.Equals(l.EntityName, entityName, StringComparison.OrdinalIgnoreCase) && l.EntityId == entityId)
            .OrderByDescending(l => l.CreatedAtUtc)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<PagedResult<AuditLog>> GetPagedAsync(
        int page,
        int pageSize,
        string? entityName = null,
        string? action = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<AuditLog> query = Logs;
        if (!string.IsNullOrWhiteSpace(entityName))
            query = query.Where(l => string.Equals(l.EntityName, entityName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(l => string.Equals(l.Action, action.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(l =>
                l.EntityName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                l.Action.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                l.PerformedBy.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                l.Details.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = query.OrderByDescending(l => l.CreatedAtUtc).ToList();
        var items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult(new PagedResult<AuditLog>(items, page, pageSize, ordered.Count));
    }
}

internal sealed class FakeDateTimeProvider(DateTime utcNow) : IDateTimeProvider
{
    public DateTime UtcNow { get; set; } = utcNow;
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; } = Guid.NewGuid();
    public string? Email { get; set; } = "hr@interface.com";
    public string? Role { get; set; } = UserRoles.HR;
    public Guid? EmployeeId { get; set; }
}

internal sealed class FakePayrollConfigurationProvider(PayrollConfiguration configuration)
    : IPayrollConfigurationProvider
{
    public PayrollConfiguration GetConfiguration() => configuration;
}

internal sealed class InMemoryEmployeeRepository : IEmployeeRepository, IUnitOfWork
{
    private readonly List<Employee> _employees = [];
    public int SaveChangesCount { get; private set; }

    public Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_employees.FirstOrDefault(e => e.Id == id));

    public Task<Employee?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Employee>>(_employees.ToList());

    public Task<bool> ExistsByEmailAsync(
        string normalizedEmail,
        Guid? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        bool exists = _employees.Any(e =>
            e.Email == normalizedEmail && (!excludeEmployeeId.HasValue || e.Id != excludeEmployeeId.Value));
        return Task.FromResult(exists);
    }

    public Task<bool> ExistsByCodeAsync(
        string normalizedCode,
        Guid? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        bool exists = _employees.Any(e =>
            e.Code == normalizedCode && (!excludeEmployeeId.HasValue || e.Id != excludeEmployeeId.Value));
        return Task.FromResult(exists);
    }

    public Task<PagedResult<Employee>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        string? department,
        EmployeeStatus? status,
        decimal? minSalary = null,
        decimal? maxSalary = null,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<Employee> query = _employees;

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLowerInvariant();
            query = query.Where(e =>
                e.FullName.ToLowerInvariant().Contains(term) ||
                e.Email.ToLowerInvariant().Contains(term) ||
                e.JobTitle.ToLowerInvariant().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(department))
        {
            query = query.Where(e => e.Department.Equals(department.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (status.HasValue)
        {
            query = query.Where(e => e.Status == status.Value);
        }

        var list = query.OrderBy(e => e.FullName).ToList();
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult(new PagedResult<Employee>(items, page, pageSize, list.Count));
    }

    public Task<IReadOnlyList<string>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> departments = _employees.Select(e => e.Department).Distinct().OrderBy(d => d).ToList();
        return Task.FromResult(departments);
    }

    public Task<Application.Employees.EmployeeSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        int total = _employees.Count;
        int active = _employees.Count(e => e.Status == EmployeeStatus.Active);
        int departments = _employees.Select(e => e.Department).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        decimal payroll = Money.Round(_employees.Where(e => e.Status == EmployeeStatus.Active).Sum(e => e.BaseMonthlySalary));
        decimal avg = active > 0 ? Money.Round(payroll / active) : 0m;
        return Task.FromResult(new Application.Employees.EmployeeSummaryResponse(total, active, total - active, departments, payroll, avg));
    }

    public Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        _employees.Add(employee);
        return Task.CompletedTask;
    }

    public void Update(Employee employee)
    {
        // In-memory reference is already mutated.
    }

    public void Remove(Employee employee) => _employees.Remove(employee);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.FromResult(1);
    }
}
