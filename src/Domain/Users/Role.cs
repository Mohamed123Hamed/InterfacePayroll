using SharedKernel;

namespace Domain.Users;

public static class Permissions
{
    public const string EmployeesRead = "employees.read";
    public const string EmployeesWrite = "employees.write";
    public const string EmployeesDelete = "employees.delete";
    public const string PayrollRead = "payroll.read";
    public const string AuditRead = "audit.read";
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";

    public static readonly IReadOnlyList<string> All =
    [
        EmployeesRead,
        EmployeesWrite,
        EmployeesDelete,
        PayrollRead,
        AuditRead,
        UsersManage,
        RolesManage
    ];
}

public sealed class Role : Entity
{
    private Role()
    {
    }

    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string PermissionsCsv { get; private set; } = string.Empty;

    public IReadOnlyList<string> GetPermissions() =>
        string.IsNullOrWhiteSpace(PermissionsCsv)
            ? []
            : PermissionsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static Role Create(string name, string description, IEnumerable<string> permissions, DateTime utcNow)
    {
        return new Role
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Description = description.Trim(),
            PermissionsCsv = string.Join(',', permissions.Distinct(StringComparer.OrdinalIgnoreCase)),
            CreatedAtUtc = utcNow
        };
    }

    public void Update(string name, string description, IEnumerable<string> permissions, DateTime utcNow)
    {
        Name = name.Trim();
        Description = description.Trim();
        PermissionsCsv = string.Join(',', permissions.Distinct(StringComparer.OrdinalIgnoreCase));
        UpdatedAtUtc = utcNow;
    }
}

public static class RoleErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("Role.NotFound", $"Role '{id}' was not found.");

    public static Error NameNotUnique(string name) =>
        Error.Conflict("Role.NameNotUnique", $"A role named '{name}' already exists.");

    public static Error SystemRoleProtected(string name) =>
        Error.Problem("Role.SystemRoleProtected", $"Built-in system role '{name}' cannot be deleted.");
}

public static class UserErrors
{
    public static Error NotFound(Guid id) =>
        Error.NotFound("User.NotFound", $"User '{id}' was not found.");

    public static Error EmailNotUnique(string email) =>
        Error.Conflict("User.EmailNotUnique", $"A user with email '{email}' already exists.");

    public static readonly Error CannotDeleteSelf =
        Error.Problem("User.CannotDeleteSelf", "You cannot delete your own currently signed-in account.");
}
