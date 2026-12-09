using Application.Abstractions.Messaging;

namespace Application.Settings;

public sealed record GetSystemSettingsQuery : IQuery<SystemSettingResponse>;
