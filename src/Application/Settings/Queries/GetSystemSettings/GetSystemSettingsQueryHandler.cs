using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using SharedKernel;

namespace Application.Settings;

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
