using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Auth;
using Application.Employees;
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
}
