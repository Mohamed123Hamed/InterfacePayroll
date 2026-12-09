using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Audit;
using Domain.Settings;
using Domain.Users;
using SharedKernel;

namespace Application.Settings;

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
