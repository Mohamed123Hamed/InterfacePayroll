using Domain.Users;

namespace Application.Users;

public sealed record UserResponse(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    Guid? EmployeeId,
    DateTime CreatedAtUtc)
{
    public static UserResponse FromEntity(User user) => new(
        user.Id,
        user.FullName,
        user.Email,
        user.Role,
        user.EmployeeId,
        user.CreatedAtUtc);
}

public sealed record CreateUserRequest(
    string FullName,
    string Email,
    string Password,
    string Role,
    Guid? EmployeeId = null);

public sealed record UpdateUserRequest(
    string FullName,
    string Email,
    string Role,
    string? NewPassword = null,
    Guid? EmployeeId = null);

public sealed record AssignUserRoleRequest(string? Role);
