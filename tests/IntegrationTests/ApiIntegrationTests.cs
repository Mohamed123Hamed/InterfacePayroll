using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Auth;
using Application.Employees;
using Application.Roles;
using Application.Settings;
using Application.Users;
using Domain.Employees;
using Domain.Payroll;
using Infrastructure.Database;
using SharedKernel;

namespace IntegrationTests;

public sealed class ApiIntegrationTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email, string password)
    {
        var client = factory.CreateClient();
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        loginResponse.EnsureSuccessStatusCode();

        var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(auth);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Equal("Healthy", body);
    }

    [Fact]
    public async Task GetEmployees_WithoutToken_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/api/employees");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task HrCanListCreateAndDetectDuplicateEmailWithRfc7807()
    {
        var client = await CreateAuthenticatedClientAsync("hr@interface.com", "Hr@123456");

        var listResponse = await client.GetAsync("/api/employees?page=1&pageSize=3&department=Engineering");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var paged = await listResponse.Content.ReadFromJsonAsync<PagedResult<EmployeeResponse>>(JsonOptions);
        Assert.NotNull(paged);
        Assert.True(paged.TotalCount >= 3);

        var createRequest = new CreateEmployeeRequest(
            "Tariq Nabil",
            "tariq.nabil@interface.com",
            "DevOps Engineer",
            "Engineering",
            new DateOnly(2025, 2, 1),
            16000m,
            EmployeeStatus.Active,
            500m,
            1000m,
            0m);

        var createdResponse = await client.PostAsJsonAsync("/api/employees", createRequest);
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);

        var duplicateResponse = await client.PostAsJsonAsync("/api/employees", createRequest);
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

        string conflictBody = await duplicateResponse.Content.ReadAsStringAsync();
        Assert.Contains("Employee.EmailNotUnique", conflictBody);
    }

    [Fact]
    public async Task CreateEmployee_WithInvalidPayload_ReturnsBadRequestProblemDetails()
    {
        var client = await CreateAuthenticatedClientAsync("hr@interface.com", "Hr@123456");

        var invalidRequest = new CreateEmployeeRequest(
            "",
            "not-valid-email",
            "",
            "",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
            0m);

        var response = await client.PostAsJsonAsync("/api/employees", invalidRequest);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Validation Error", body);
        Assert.Contains("HireDate", body);
    }

    [Fact]
    public async Task Payslip_ActiveEmployeeReturns200_InactiveEmployeeReturns422()
    {
        var client = await CreateAuthenticatedClientAsync("hr@interface.com", "Hr@123456");

        var activeResponse = await client.GetAsync($"/api/employees/{DatabaseSeeder.DemoEmployeeId}/payslip?month=2026-03");
        Assert.Equal(HttpStatusCode.OK, activeResponse.StatusCode);
        var payslip = await activeResponse.Content.ReadFromJsonAsync<Payslip>(JsonOptions);
        Assert.NotNull(payslip);
        Assert.Equal(21700m, payslip.GrossSalary);
        Assert.Equal(17560m, payslip.NetSalary);

        var inactiveList = await client.GetFromJsonAsync<PagedResult<EmployeeResponse>>(
            "/api/employees?status=Inactive",
            JsonOptions);
        Assert.NotNull(inactiveList);
        Assert.NotEmpty(inactiveList.Items);

        var inactivePayslip = await client.GetAsync($"/api/employees/{inactiveList.Items[0].Id}/payslip?month=2026-03");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, inactivePayslip.StatusCode);
        string errorBody = await inactivePayslip.Content.ReadAsStringAsync();
        Assert.Contains("Employee.Inactive", errorBody);
    }

    [Fact]
    public async Task EmployeeRole_CanViewOwnPayslip_CannotListOrViewOthers()
    {
        var employeeClient = await CreateAuthenticatedClientAsync("sara.ahmed@interface.com", "Emp@123456");

        var ownPayslip = await employeeClient.GetAsync($"/api/employees/{DatabaseSeeder.DemoEmployeeId}/payslip?month=2026-03");
        Assert.Equal(HttpStatusCode.OK, ownPayslip.StatusCode);

        var listAttempt = await employeeClient.GetAsync("/api/employees");
        Assert.Equal(HttpStatusCode.Forbidden, listAttempt.StatusCode);

        var otherPayslipAttempt = await employeeClient.GetAsync($"/api/employees/{Guid.NewGuid()}/payslip?month=2026-03");
        Assert.Equal(HttpStatusCode.Forbidden, otherPayslipAttempt.StatusCode);
    }

    [Fact]
    public async Task SummaryAndAuditLogsEndpoints_ReturnExpectedData()
    {
        var client = await CreateAuthenticatedClientAsync("hr@interface.com", "Hr@123456");

        var summaryResponse = await client.GetAsync("/api/employees/summary");
        Assert.Equal(HttpStatusCode.OK, summaryResponse.StatusCode);
        var summary = await summaryResponse.Content.ReadFromJsonAsync<EmployeeSummaryResponse>(JsonOptions);
        Assert.NotNull(summary);
        Assert.True(summary.TotalEmployees >= 24);
        Assert.True(summary.ActiveEmployees >= 20);
        Assert.True(summary.TotalMonthlyBasePayroll > 0m);

        var auditResponse = await client.GetAsync($"/api/employees/{DatabaseSeeder.DemoEmployeeId}/audit-logs");
        Assert.Equal(HttpStatusCode.OK, auditResponse.StatusCode);
        var logs = await auditResponse.Content.ReadFromJsonAsync<List<AuditLogResponse>>(JsonOptions);
        Assert.NotNull(logs);
        Assert.NotEmpty(logs);
    }

    [Fact]
    public async Task SystemSettings_CanToggleAutoAndManualCodeModes()
    {
        var client = await CreateAuthenticatedClientAsync("hr@interface.com", "Hr@123456");

        var getResponse = await client.GetAsync("/api/settings");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var initial = await getResponse.Content.ReadFromJsonAsync<SystemSettingResponse>(JsonOptions);
        Assert.NotNull(initial);
        Assert.True(initial.AutoGenerateEmployeeCode);

        var updatePayload = new UpdateSystemSettingsRequest(
            "Interface Corp",
            false,
            "INT-",
            100,
            4,
            "USD");
        var putResponse = await client.PutAsJsonAsync("/api/settings", updatePayload);
        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);
        var updated = await putResponse.Content.ReadFromJsonAsync<SystemSettingResponse>(JsonOptions);
        Assert.NotNull(updated);
        Assert.False(updated.AutoGenerateEmployeeCode);
        Assert.Equal("INT-0100", updated.NextEmployeeCodePreview);

        // Restore auto mode so subsequent tests remain independent
        await client.PutAsJsonAsync("/api/settings", new UpdateSystemSettingsRequest(
            initial.CompanyName, true, initial.EmployeeCodePrefix, initial.EmployeeCodeNextNumber, initial.EmployeeCodePadding, initial.DefaultCurrency));
    }

    [Fact]
    public async Task UsersAndRolesEndpoints_SupportCrudRoleAssignmentAndSystemRoleProtection()
    {
        var client = await CreateAuthenticatedClientAsync("hr@interface.com", "Hr@123456");

        var roles = await client.GetFromJsonAsync<List<RoleResponse>>("/api/roles", JsonOptions);
        Assert.NotNull(roles);
        var hrRole = roles.First(r => r.Name == "HR");

        // Built-in HR role must be protected from deletion
        var deleteHrAttempt = await client.DeleteAsync($"/api/roles/{hrRole.Id}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, deleteHrAttempt.StatusCode);

        // Create and delete a custom role
        var createdRoleResp = await client.PostAsJsonAsync("/api/roles", new SaveRoleRequest(
            "Auditor", "Read-only audit access", ["employees.read", "audit.read"]));
        Assert.Equal(HttpStatusCode.Created, createdRoleResp.StatusCode);
        var createdRole = await createdRoleResp.Content.ReadFromJsonAsync<RoleResponse>(JsonOptions);
        Assert.NotNull(createdRole);

        // Create user, assign role, then delete user
        var createdUserResp = await client.PostAsJsonAsync("/api/users", new CreateUserRequest(
            "Audit User", "auditor.test@interface.com", "Pass@1234", "Employee"));
        Assert.Equal(HttpStatusCode.Created, createdUserResp.StatusCode);
        var createdUser = await createdUserResp.Content.ReadFromJsonAsync<UserResponse>(JsonOptions);
        Assert.NotNull(createdUser);

        var assignResp = await client.PatchAsJsonAsync($"/api/users/{createdUser.Id}/role", new AssignUserRoleRequest("Auditor"));
        Assert.Equal(HttpStatusCode.OK, assignResp.StatusCode);
        var assignedUser = await assignResp.Content.ReadFromJsonAsync<UserResponse>(JsonOptions);
        Assert.Equal("Auditor", assignedUser?.Role);

        var deleteUserResp = await client.DeleteAsync($"/api/users/{createdUser.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteUserResp.StatusCode);

        var deleteRoleResp = await client.DeleteAsync($"/api/roles/{createdRole.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRoleResp.StatusCode);
    }

    [Fact]
    public async Task SecurityHeaders_ArePresentOnResponses()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/health");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").First());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").First());
    }
}
