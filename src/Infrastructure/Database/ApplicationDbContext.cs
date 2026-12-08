using Application.Abstractions.Data;
using Domain.Audit;
using Domain.Employees;
using Domain.Settings;
using Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Employee>(builder =>
        {
            builder.ToTable("Employees");
            builder.HasKey(e => e.Id);

            builder.Property(e => e.Code)
                .IsRequired()
                .HasMaxLength(Employee.CodeMaxLength);

            builder.Property(e => e.FullName)
                .IsRequired()
                .HasMaxLength(Employee.FullNameMaxLength);

            builder.Property(e => e.Email)
                .IsRequired()
                .HasMaxLength(Employee.EmailMaxLength);

            builder.HasIndex(e => e.Email).IsUnique();

            builder.Property(e => e.JobTitle)
                .IsRequired()
                .HasMaxLength(Employee.JobTitleMaxLength);

            builder.Property(e => e.Department)
                .IsRequired()
                .HasMaxLength(Employee.DepartmentMaxLength);

            builder.Property(e => e.BaseMonthlySalary).HasPrecision(18, 2);
            builder.Property(e => e.TransportAllowance).HasPrecision(18, 2);
            builder.Property(e => e.HousingAllowance).HasPrecision(18, 2);
            builder.Property(e => e.OtherDeductions).HasPrecision(18, 2);

            builder.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();
        });

        modelBuilder.Entity<User>(builder =>
        {
            builder.ToTable("Users");
            builder.HasKey(u => u.Id);

            builder.Property(u => u.Email).IsRequired().HasMaxLength(256);
            builder.HasIndex(u => u.Email).IsUnique();
            builder.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(512);
            builder.Property(u => u.Role).IsRequired().HasMaxLength(50);
        });

        modelBuilder.Entity<Role>(builder =>
        {
            builder.ToTable("Roles");
            builder.HasKey(r => r.Id);
            builder.Property(r => r.Name).IsRequired().HasMaxLength(50);
            builder.HasIndex(r => r.Name).IsUnique();
            builder.Property(r => r.Description).IsRequired().HasMaxLength(250);
            builder.Property(r => r.PermissionsCsv).IsRequired().HasMaxLength(1000);
        });

        modelBuilder.Entity<AuditLog>(builder =>
        {
            builder.ToTable("AuditLogs");
            builder.HasKey(a => a.Id);

            builder.Property(a => a.EntityName).IsRequired().HasMaxLength(100);
            builder.Property(a => a.Action).IsRequired().HasMaxLength(50);
            builder.Property(a => a.PerformedBy).IsRequired().HasMaxLength(256);
            builder.Property(a => a.Details).IsRequired().HasMaxLength(2000);
            builder.HasIndex(a => new { a.EntityName, a.EntityId });
        });

        modelBuilder.Entity<SystemSetting>(builder =>
        {
            builder.ToTable("SystemSettings");
            builder.HasKey(s => s.Id);
            builder.Property(s => s.CompanyName).IsRequired().HasMaxLength(SystemSetting.CompanyNameMaxLength);
            builder.Property(s => s.EmployeeCodePrefix).IsRequired().HasMaxLength(SystemSetting.PrefixMaxLength);
            builder.Property(s => s.DefaultCurrency).IsRequired().HasMaxLength(10);
        });
    }
}
