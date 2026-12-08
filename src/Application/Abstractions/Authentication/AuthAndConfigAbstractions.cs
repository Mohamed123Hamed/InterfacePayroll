using Domain.Payroll;
using Domain.Users;

namespace Application.Abstractions.Authentication;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface ITokenProvider
{
    string Create(User user);
    int ExpirationMinutes { get; }
}

public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Email { get; }
    string? Role { get; }
    Guid? EmployeeId { get; }
    bool IsHr => string.Equals(Role, UserRoles.HR, StringComparison.OrdinalIgnoreCase);
}

public interface IPayrollConfigurationProvider
{
    PayrollConfiguration GetConfiguration();
}
