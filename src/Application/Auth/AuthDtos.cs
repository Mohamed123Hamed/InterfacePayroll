namespace Application.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed record AuthResponse(
    string AccessToken,
    int ExpiresInMinutes,
    string Email,
    string FullName,
    string Role,
    Guid? EmployeeId);
