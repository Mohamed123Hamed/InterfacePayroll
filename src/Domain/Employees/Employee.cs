using Domain.Payroll;
using SharedKernel;

namespace Domain.Employees;

public sealed class Employee : Entity
{
    public const int CodeMaxLength = 30;
    public const int FullNameMaxLength = 100;
    public const int EmailMaxLength = 256;
    public const int JobTitleMaxLength = 100;
    public const int DepartmentMaxLength = 100;

    private Employee()
    {
    }

    public string Code { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string JobTitle { get; private set; } = string.Empty;
    public string Department { get; private set; } = string.Empty;
    public DateOnly HireDate { get; private set; }
    public decimal BaseMonthlySalary { get; private set; }
    public decimal TransportAllowance { get; private set; }
    public decimal HousingAllowance { get; private set; }
    public decimal OtherDeductions { get; private set; }
    public EmployeeStatus Status { get; private set; }

    public decimal TotalAllowances => Money.Round(TransportAllowance + HousingAllowance);

    public static Employee Create(
        string fullName,
        string email,
        string jobTitle,
        string department,
        DateOnly hireDate,
        decimal baseMonthlySalary,
        EmployeeStatus status,
        decimal transportAllowance,
        decimal housingAllowance,
        decimal otherDeductions,
        DateTime utcNow,
        Guid? id = null,
        string code = "")
    {
        return new Employee
        {
            Id = id ?? Guid.NewGuid(),
            Code = code.Trim().ToUpperInvariant(),
            FullName = fullName.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            JobTitle = jobTitle.Trim(),
            Department = department.Trim(),
            HireDate = hireDate,
            BaseMonthlySalary = Money.Round(baseMonthlySalary),
            TransportAllowance = Money.Round(transportAllowance),
            HousingAllowance = Money.Round(housingAllowance),
            OtherDeductions = Money.Round(otherDeductions),
            Status = status,
            CreatedAtUtc = utcNow
        };
    }

    public void Update(
        string fullName,
        string email,
        string jobTitle,
        string department,
        DateOnly hireDate,
        decimal baseMonthlySalary,
        EmployeeStatus status,
        decimal transportAllowance,
        decimal housingAllowance,
        decimal otherDeductions,
        DateTime utcNow,
        string? code = null)
    {
        if (!string.IsNullOrWhiteSpace(code))
        {
            Code = code.Trim().ToUpperInvariant();
        }
        FullName = fullName.Trim();
        Email = email.Trim().ToLowerInvariant();
        JobTitle = jobTitle.Trim();
        Department = department.Trim();
        HireDate = hireDate;
        BaseMonthlySalary = Money.Round(baseMonthlySalary);
        TransportAllowance = Money.Round(transportAllowance);
        HousingAllowance = Money.Round(housingAllowance);
        OtherDeductions = Money.Round(otherDeductions);
        Status = status;
        UpdatedAtUtc = utcNow;
    }
}
