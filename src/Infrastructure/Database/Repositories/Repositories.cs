using Application.Abstractions.Data;
using Domain.Audit;
using Domain.Employees;
using Domain.Settings;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Infrastructure.Database.Repositories;

internal abstract class GenericRepository<TEntity>(ApplicationDbContext dbContext) : IRepository<TEntity>
    where TEntity : Entity
{
    protected ApplicationDbContext DbContext { get; } = dbContext;
    protected DbSet<TEntity> DbSet => DbContext.Set<TEntity>();

    public virtual async Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await DbSet.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public virtual async Task<TEntity?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        await DbSet.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public virtual async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await DbSet.AsNoTracking().ToListAsync(cancellationToken);

    public virtual async Task AddAsync(TEntity entity, CancellationToken cancellationToken = default) =>
        await DbSet.AddAsync(entity, cancellationToken);

    public virtual void Update(TEntity entity) => DbSet.Update(entity);

    public virtual void Remove(TEntity entity) => DbSet.Remove(entity);

    protected static async Task<PagedResult<TEntity>> ToPagedResultAsync(
        IQueryable<TEntity> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        int normalizedPage = page < 1 ? 1 : page;
        int normalizedPageSize = pageSize < 1 ? 10 : Math.Min(pageSize, 100);

        int totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TEntity>(items, normalizedPage, normalizedPageSize, totalCount);
    }
}

internal sealed class EmployeeRepository(ApplicationDbContext dbContext)
    : GenericRepository<Employee>(dbContext), IEmployeeRepository
{
    public async Task<bool> ExistsByEmailAsync(
        string normalizedEmail,
        Guid? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .AnyAsync(
                e => e.Email == normalizedEmail && (!excludeEmployeeId.HasValue || e.Id != excludeEmployeeId.Value),
                cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(
        string normalizedCode,
        Guid? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .AnyAsync(
                e => e.Code == normalizedCode && (!excludeEmployeeId.HasValue || e.Id != excludeEmployeeId.Value),
                cancellationToken);
    }

    public async Task<PagedResult<Employee>> GetPagedAsync(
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
        IQueryable<Employee> query = DbSet.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLowerInvariant();
            query = query.Where(e =>
                e.Code.ToLower().Contains(term) ||
                e.FullName.ToLower().Contains(term) ||
                e.Email.ToLower().Contains(term) ||
                e.JobTitle.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(department))
        {
            string dept = department.Trim().ToLowerInvariant();
            query = query.Where(e => e.Department.ToLower() == dept);
        }

        if (status.HasValue)
        {
            query = query.Where(e => e.Status == status.Value);
        }

        if (minSalary.HasValue)
        {
            query = query.Where(e => e.BaseMonthlySalary >= minSalary.Value);
        }

        if (maxSalary.HasValue)
        {
            query = query.Where(e => e.BaseMonthlySalary <= maxSalary.Value);
        }

        bool desc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        query = sortBy?.ToLowerInvariant() switch
        {
            "hiredate" => desc ? query.OrderByDescending(e => e.HireDate) : query.OrderBy(e => e.HireDate),
            "basemonthlysalary" => desc ? query.OrderByDescending(e => (double)e.BaseMonthlySalary) : query.OrderBy(e => (double)e.BaseMonthlySalary),
            "code" => desc ? query.OrderByDescending(e => e.Code) : query.OrderBy(e => e.Code),
            _ => desc ? query.OrderByDescending(e => e.FullName) : query.OrderBy(e => e.FullName)
        };

        return await ToPagedResultAsync(query, page, pageSize, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        return await DbSet
            .AsNoTracking()
            .Select(e => e.Department)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync(cancellationToken);
    }

    public async Task<Application.Employees.EmployeeSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        IQueryable<Employee> query = DbSet.AsNoTracking();

        int total = await query.CountAsync(cancellationToken);
        int active = await query.CountAsync(e => e.Status == EmployeeStatus.Active, cancellationToken);
        int inactive = total - active;
        int departments = await query.Select(e => e.Department).Distinct().CountAsync(cancellationToken);

        double rawActiveSum = active > 0
            ? await query
                .Where(e => e.Status == EmployeeStatus.Active)
                .SumAsync(e => (double)e.BaseMonthlySalary, cancellationToken)
            : 0d;

        decimal totalActivePayroll = Domain.Payroll.Money.Round((decimal)rawActiveSum);
        decimal avgSalary = active > 0
            ? Domain.Payroll.Money.Round(totalActivePayroll / active)
            : 0m;

        return new Application.Employees.EmployeeSummaryResponse(
            total,
            active,
            inactive,
            departments,
            totalActivePayroll,
            avgSalary);
    }
}

internal sealed class UserRepository(ApplicationDbContext dbContext)
    : GenericRepository<User>(dbContext), IUserRepository
{
    public async Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        await DbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

    public async Task<bool> ExistsByEmailAsync(
        string normalizedEmail,
        Guid? excludeUserId = null,
        CancellationToken cancellationToken = default) =>
        await DbSet.AsNoTracking().AnyAsync(
            u => u.Email == normalizedEmail && (!excludeUserId.HasValue || u.Id != excludeUserId.Value),
            cancellationToken);

    public async Task<PagedResult<User>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        string? role,
        CancellationToken cancellationToken = default)
    {
        IQueryable<User> query = DbSet.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(role))
        {
            string r = role.Trim().ToLowerInvariant();
            query = query.Where(u => u.Role.ToLower() == r);
        }

        return await ToPagedResultAsync(query.OrderBy(u => u.FullName), page, pageSize, cancellationToken);
    }
}

internal sealed class RoleRepository(ApplicationDbContext dbContext)
    : GenericRepository<Role>(dbContext), IRoleRepository
{
    public async Task<bool> ExistsByNameAsync(
        string name,
        Guid? excludeRoleId = null,
        CancellationToken cancellationToken = default)
    {
        string normalized = name.Trim().ToLowerInvariant();
        return await DbSet
            .AsNoTracking()
            .AnyAsync(
                r => r.Name.ToLower() == normalized && (!excludeRoleId.HasValue || r.Id != excludeRoleId.Value),
                cancellationToken);
    }
}

internal sealed class AuditLogRepository(ApplicationDbContext dbContext)
    : GenericRepository<AuditLog>(dbContext), IAuditLogRepository
{
    public async Task<IReadOnlyList<AuditLog>> GetByEntityAsync(
        string entityName,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        string normalized = entityName.Trim().ToLowerInvariant();
        return await DbSet
            .AsNoTracking()
            .Where(a => a.EntityName.ToLower() == normalized && a.EntityId == entityId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<AuditLog>> GetPagedAsync(
        int page,
        int pageSize,
        string? entityName = null,
        string? action = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<AuditLog> query = DbSet.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(entityName))
        {
            string normalizedEntity = entityName.Trim().ToLowerInvariant();
            query = query.Where(a => a.EntityName.ToLower() == normalizedEntity);
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            string normalizedAction = action.Trim().ToLowerInvariant();
            query = query.Where(a => a.Action.ToLower() == normalizedAction);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLowerInvariant();
            query = query.Where(a =>
                a.EntityName.ToLower().Contains(term) ||
                a.Action.ToLower().Contains(term) ||
                a.PerformedBy.ToLower().Contains(term) ||
                a.Details.ToLower().Contains(term));
        }

        return await ToPagedResultAsync(query.OrderByDescending(a => a.CreatedAtUtc), page, pageSize, cancellationToken);
    }
}

internal sealed class SystemSettingRepository(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : ISystemSettingRepository
{
    public async Task<SystemSetting> GetOrCreateAsync(CancellationToken cancellationToken = default)
    {
        var setting = await dbContext.SystemSettings
            .OrderBy(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (setting is not null)
        {
            return setting;
        }

        int count = await dbContext.Employees.CountAsync(cancellationToken);
        setting = SystemSetting.CreateDefault(count + 1, dateTimeProvider.UtcNow);
        await dbContext.SystemSettings.AddAsync(setting, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return setting;
    }

    public void Update(SystemSetting setting) => dbContext.SystemSettings.Update(setting);
}
