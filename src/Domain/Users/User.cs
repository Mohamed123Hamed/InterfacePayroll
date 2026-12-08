using SharedKernel;

namespace Domain.Users;

public static class UserRoles
{
    public const string HR = "HR";
    public const string Employee = "Employee";
}

public sealed class User : Entity
{
    private User()
    {
    }

    public string Email { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string Role { get; private set; } = UserRoles.Employee;
    public Guid? EmployeeId { get; private set; }

    public static User Create(
        string email,
        string fullName,
        string passwordHash,
        string role,
        DateTime utcNow,
        Guid? employeeId = null,
        Guid? id = null)
    {
        return new User
        {
            Id = id ?? Guid.NewGuid(),
            Email = email.Trim().ToLowerInvariant(),
            FullName = fullName.Trim(),
            PasswordHash = passwordHash,
            Role = role,
            EmployeeId = employeeId,
            CreatedAtUtc = utcNow
        };
    }
}

public static class AuthErrors
{
    public static readonly Error InvalidCredentials =
        Error.Unauthorized("Auth.InvalidCredentials", "Invalid email or password.");

    public static readonly Error Forbidden =
        Error.Forbidden("Auth.Forbidden", "You do not have permission to access this resource.");
}
