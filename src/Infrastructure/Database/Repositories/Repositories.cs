using Application.Abstractions.Data;
using Domain.Employees;
using Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Infrastructure.Database.Repositories;

internal sealed class EmployeeRepository(ApplicationDbContext dbContext) : IEmployeeRepository
{
    public async Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<bool> ExistsByEmailAsync(
        string normalizedEmail,
        Guid? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Employees
            .AsNoTracking()
            .AnyAsync(
                e => e.Email == normalizedEmail && (!excludeEmployeeId.HasValue || e.Id != excludeEmployeeId.Value),
                cancellationToken);
    }

    public async Task<PagedResult<Employee>> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        string? department,
        EmployeeStatus? status,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Employee> query = dbContext.Employees.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLowerInvariant();
            query = query.Where(e =>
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

        int totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(e => e.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Employee>(items, page, pageSize, totalCount);
    }

    public async Task<IReadOnlyList<string>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Employees
            .AsNoTracking()
            .Select(e => e.Department)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync(cancellationToken);
    }

    public async Task<Application.Employees.EmployeeSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var employees = await dbContext.Employees
            .AsNoTracking()
            .Select(e => new { e.Status, e.Department, e.BaseMonthlySalary })
            .ToListAsync(cancellationToken);

        int total = employees.Count;
        int active = employees.Count(e => e.Status == EmployeeStatus.Active);
        int inactive = total - active;
        int departments = employees.Select(e => e.Department).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        decimal totalActivePayroll = Domain.Payroll.Money.Round(
            employees.Where(e => e.Status == EmployeeStatus.Active).Sum(e => e.BaseMonthlySalary));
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

    public async Task AddAsync(Employee employee, CancellationToken cancellationToken = default) =>
        await dbContext.Employees.AddAsync(employee, cancellationToken);

    public void Update(Employee employee) =>
        dbContext.Employees.Update(employee);

    public void Remove(Employee employee) =>
        dbContext.Employees.Remove(employee);
}

internal sealed class UserRepository(ApplicationDbContext dbContext) : IUserRepository
{
    public async Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);
}

internal sealed class AuditLogRepository(ApplicationDbContext dbContext) : IAuditLogRepository
{
    public async Task AddAsync(Domain.Audit.AuditLog log, CancellationToken cancellationToken = default) =>
        await dbContext.AuditLogs.AddAsync(log, cancellationToken);

    public async Task<IReadOnlyList<Domain.Audit.AuditLog>> GetByEntityAsync(
        string entityName,
        Guid entityId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.AuditLogs
            .AsNoTracking()
            .Where(a => a.EntityName == entityName && a.EntityId == entityId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }
}
