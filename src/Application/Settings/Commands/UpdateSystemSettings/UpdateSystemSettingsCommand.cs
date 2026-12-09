using Application.Abstractions.Messaging;

namespace Application.Settings;

public sealed record UpdateSystemSettingsCommand(
    string CompanyName,
    bool AutoGenerateEmployeeCode,
    string EmployeeCodePrefix,
    int EmployeeCodeNextNumber,
    int EmployeeCodePadding,
    string DefaultCurrency) : ICommand<SystemSettingResponse>;
