using EmployeeAccounting.Domain.Constants;
using EmployeeAccounting.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeAccounting.Infrastructure.Persistence;

/// <summary>
/// Контекст базы данных EF Core для PostgreSQL.
/// </summary>
public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Position> Positions => Set<Position>();

    public DbSet<Locality> Localities => Set<Locality>();

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<DocumentTemplate> DocumentTemplates => Set<DocumentTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Department>(entity =>
        {
            entity.ToTable("departments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Name)
                .HasColumnName("name")
                .HasMaxLength(DomainValidationConstants.MaxLookupNameLength)
                .IsRequired();
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Position>(entity =>
        {
            entity.ToTable("positions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Name)
                .HasColumnName("name")
                .HasMaxLength(DomainValidationConstants.MaxLookupNameLength)
                .IsRequired();
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Locality>(entity =>
        {
            entity.ToTable("localities");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Name)
                .HasColumnName("name")
                .HasMaxLength(DomainValidationConstants.MaxLookupNameLength)
                .IsRequired();
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<DocumentTemplate>(entity =>
        {
            entity.ToTable("document_templates");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Code)
                .HasColumnName("code")
                .HasMaxLength(100)
                .IsRequired();
            entity.HasIndex(x => x.Code).IsUnique();

            entity.Property(x => x.FileName)
                .HasColumnName("file_name")
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(x => x.Content)
                .HasColumnName("content")
                .HasColumnType("bytea")
                .IsRequired();

            entity.Property(x => x.UpdatedAtUtc)
                .HasColumnName("updated_at_utc")
                .IsRequired();
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("employees", table =>
            {
                table.HasCheckConstraint("ck_employees_salary_non_negative", "salary IS NULL OR salary >= 0");
            });

            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");

            entity.Property(x => x.LastName)
                .HasColumnName("last_name")
                .HasMaxLength(DomainValidationConstants.MaxNameLength)
                .IsRequired();

            entity.Property(x => x.FirstName)
                .HasColumnName("first_name")
                .HasMaxLength(DomainValidationConstants.MaxNameLength)
                .IsRequired();

            entity.Property(x => x.MiddleName)
                .HasColumnName("middle_name")
                .HasMaxLength(DomainValidationConstants.MaxNameLength)
                .IsRequired();

            entity.Property(x => x.BirthDate)
                .HasColumnName("birth_date")
                .HasColumnType("date")
                .IsRequired();

            entity.Property(x => x.BirthPlaceId)
                .HasColumnName("birth_place_id")
                .IsRequired();

            entity.Property(x => x.Phone)
                .HasColumnName("phone")
                .HasMaxLength(DomainValidationConstants.MaxPhoneLength);

            entity.Property(x => x.Email)
                .HasColumnName("email")
                .HasMaxLength(DomainValidationConstants.MaxEmailLength);

            entity.Property(x => x.Address)
                .HasColumnName("address")
                .HasMaxLength(DomainValidationConstants.MaxAddressLength);

            entity.Property(x => x.PositionId)
                .HasColumnName("position_id");

            entity.Property(x => x.DepartmentId)
                .HasColumnName("department_id");

            entity.Property(x => x.Salary)
                .HasColumnName("salary")
                .HasPrecision(18, 2);

            entity.Property(x => x.Notes)
                .HasColumnName("notes")
                .HasColumnType("text");

            entity.Property(x => x.Photo)
                .HasColumnName("photo")
                .HasColumnType("bytea");

            entity.Ignore(x => x.FullName);

            entity.HasOne(x => x.BirthPlace)
                .WithMany(l => l.Employees)
                .HasForeignKey(x => x.BirthPlaceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Position)
                .WithMany(p => p.Employees)
                .HasForeignKey(x => x.PositionId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(x => x.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(x => x.DepartmentId).HasDatabaseName("idx_employees_department_id");
            entity.HasIndex(x => x.BirthDate).HasDatabaseName("idx_employees_birth_date");
            entity.HasIndex(x => x.LastName).HasDatabaseName("idx_employees_last_name");
        });
    }
}
