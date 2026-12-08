using Application.Abstractions.Authentication;
using Domain.Payroll;
using Microsoft.Extensions.Options;

namespace Infrastructure.Settings;

public sealed class PayrollOptions
{
    public const string SectionName = "Payroll";

    public List<TaxBracketOption> TaxBrackets { get; set; } = [];
    public decimal SocialInsuranceRate { get; set; }
    public decimal? SocialInsuranceCap { get; set; }
}

public sealed class TaxBracketOption
{
    public decimal MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public decimal Rate { get; set; }
}

internal sealed class PayrollConfigurationProvider(IOptions<PayrollOptions> options)
    : IPayrollConfigurationProvider
{
    public PayrollConfiguration GetConfiguration()
    {
        var opts = options.Value;
        var brackets = opts.TaxBrackets
            .Select(b => new TaxBracket(b.MinAmount, b.MaxAmount, b.Rate))
            .ToList();

        return new PayrollConfiguration(
            brackets,
            opts.SocialInsuranceRate,
            opts.SocialInsuranceCap);
    }
}

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 120;
}
