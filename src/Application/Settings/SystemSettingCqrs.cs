using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Settings;
using Domain.Users;
using FluentValidation;
using SharedKernel;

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

public sealed record GetSystemSettingsQuery : IQuery<SystemSettingResponse>;

public sealed class GetSystemSettingsQueryHandler(
    ISystemSettingRepository settingRepository) : IQueryHandler<GetSystemSettingsQuery, SystemSettingResponse>
{
    public async Task<Result<SystemSettingResponse>> Handle(
        GetSystemSettingsQuery query,
        CancellationToken cancellationToken = default)
    {
        var setting = await settingRepository.GetOrCreateAsync(cancellationToken);
        return Result.Success(SystemSettingResponse.FromEntity(setting));
    }
}

public sealed record UpdateSystemSettingsCommand(
    string CompanyName,
    bool AutoGenerateEmployeeCode,
    string EmployeeCodePrefix,
    int EmployeeCodeNextNumber,
    int EmployeeCodePadding,
    string DefaultCurrency) : ICommand<SystemSettingResponse>;

public sealed class UpdateSystemSettingsCommandValidator : AbstractValidator<UpdateSystemSettingsCommand>
{
    public UpdateSystemSettingsCommandValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(SystemSetting.CompanyNameMaxLength);
        RuleFor(x => x.EmployeeCodePrefix).NotEmpty().MaximumLength(SystemSetting.PrefixMaxLength);
        RuleFor(x => x.EmployeeCodeNextNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.EmployeeCodePadding).InclusiveBetween(1, 8);
        RuleFor(x => x.DefaultCurrency).NotEmpty().MaximumLength(10);
    }
}

public sealed class UpdateSystemSettingsCommandHandler(
    ISystemSettingRepository settingRepository,
    IAuditLogRepository auditLogRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    ICurrentUser currentUser) : ICommandHandler<UpdateSystemSettingsCommand, SystemSettingResponse>
{
    public async Task<Result<SystemSettingResponse>> Handle(
        UpdateSystemSettingsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsHr)
        {
            return Result.Failure<SystemSettingResponse>(AuthErrors.Forbidden);
        }

        DateTime now = dateTimeProvider.UtcNow;
        var setting = await settingRepository.GetOrCreateAsync(cancellationToken);
        setting.Update(
            command.CompanyName,
            command.AutoGenerateEmployeeCode,
            command.EmployeeCodePrefix,
            command.EmployeeCodeNextNumber,
            command.EmployeeCodePadding,
            command.DefaultCurrency,
            now);

        settingRepository.Update(setting);
        await auditLogRepository.AddAsync(
            AuditLog.Create(
                nameof(SystemSetting),
                setting.Id,
                "Updated",
                currentUser.Email ?? "system",
                $"Updated system settings: Company='{setting.CompanyName}', CodeMode={(setting.AutoGenerateEmployeeCode ? "Auto" : "Manual")}, NextCode='{setting.PreviewNextEmployeeCode()}', Currency='{setting.DefaultCurrency}'.",
                now),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(SystemSettingResponse.FromEntity(setting));
    }
}
