using Domain.Settings;

namespace Application.Settings;

public sealed record SystemSettingResponse(
    Guid Id,
    string CompanyName,
    bool AutoGenerateEmployeeCode,
    string EmployeeCodePrefix,
    int EmployeeCodeNextNumber,
    int EmployeeCodePadding,
    string DefaultCurrency,
    string NextEmployeeCodePreview)
{
    public static SystemSettingResponse FromEntity(SystemSetting s) => new(
        s.Id,
        s.CompanyName,
        s.AutoGenerateEmployeeCode,
        s.EmployeeCodePrefix,
        s.EmployeeCodeNextNumber,
        s.EmployeeCodePadding,
        s.DefaultCurrency,
        s.PreviewNextEmployeeCode());
}

public sealed record UpdateSystemSettingsRequest(
    string CompanyName,
    bool AutoGenerateEmployeeCode,
    string EmployeeCodePrefix,
    int EmployeeCodeNextNumber,
    int EmployeeCodePadding,
    string DefaultCurrency);
