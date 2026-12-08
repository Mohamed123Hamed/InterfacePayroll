using SharedKernel;

namespace Domain.Settings;

public sealed class SystemSetting : Entity
{
    public const int PrefixMaxLength = 15;
    public const int CompanyNameMaxLength = 100;

    private SystemSetting()
    {
    }

    public string CompanyName { get; private set; } = "Interface";
    public bool AutoGenerateEmployeeCode { get; private set; } = true;
    public string EmployeeCodePrefix { get; private set; } = "EMP-";
    public int EmployeeCodeNextNumber { get; private set; } = 1;
    public int EmployeeCodePadding { get; private set; } = 4;
    public string DefaultCurrency { get; private set; } = "USD";

    public string PreviewNextEmployeeCode()
    {
        int padding = Math.Clamp(EmployeeCodePadding, 1, 8);
        return $"{EmployeeCodePrefix}{EmployeeCodeNextNumber.ToString().PadLeft(padding, '0')}";
    }

    public string ConsumeNextEmployeeCode(DateTime utcNow)
    {
        string code = PreviewNextEmployeeCode();
        EmployeeCodeNextNumber++;
        UpdatedAtUtc = utcNow;
        return code;
    }

    public static SystemSetting CreateDefault(int nextEmployeeNumber, DateTime utcNow) => new()
    {
        Id = Guid.NewGuid(),
        CompanyName = "Interface",
        AutoGenerateEmployeeCode = true,
        EmployeeCodePrefix = "EMP-",
        EmployeeCodeNextNumber = Math.Max(1, nextEmployeeNumber),
        EmployeeCodePadding = 4,
        DefaultCurrency = "USD",
        CreatedAtUtc = utcNow
    };

    public void Update(
        string companyName,
        bool autoGenerateEmployeeCode,
        string employeeCodePrefix,
        int employeeCodeNextNumber,
        int employeeCodePadding,
        string defaultCurrency,
        DateTime utcNow)
    {
        CompanyName = companyName.Trim();
        AutoGenerateEmployeeCode = autoGenerateEmployeeCode;
        EmployeeCodePrefix = employeeCodePrefix.Trim().ToUpperInvariant();
        EmployeeCodeNextNumber = Math.Max(1, employeeCodeNextNumber);
        EmployeeCodePadding = Math.Clamp(employeeCodePadding, 1, 8);
        DefaultCurrency = string.IsNullOrWhiteSpace(defaultCurrency) ? "USD" : defaultCurrency.Trim().ToUpperInvariant();
        UpdatedAtUtc = utcNow;
    }
}
