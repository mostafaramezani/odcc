using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WMS.Domain.Entities;

namespace WMS.Infrastructure.Persistence.Configurations;

public class EmployeeConfig : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> b)
    {
        b.ToTable("Employees");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Ignore(x => x.FullName);
        b.Property(x => x.EmployeeCode).HasMaxLength(64).IsRequired();
        b.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        b.Property(x => x.MobileNumber).HasMaxLength(32);
        b.Property(x => x.Email).HasMaxLength(200);
        b.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Section).WithMany().HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.EmployeeCode }).IsUnique();
    }
}

public class UserConfig : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("Users");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.MobileNumber).HasMaxLength(32);
        b.Property(x => x.Email).HasMaxLength(200);
        b.HasOne(x => x.Employee).WithOne(e => e.User).HasForeignKey<User>(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.MobileNumber });
    }
}

public class RoleConfig : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b)
    {
        b.ToTable("Roles");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.Name).HasMaxLength(64).IsRequired();
        b.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique();
    }
}

public class UserRoleConfig : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> b)
    {
        b.ToTable("UserRoles");
        // Matching filter so a soft-deleted User/Role consistently hides its join rows.
        b.HasQueryFilter(x => !x.User!.IsDeleted && !x.Role!.IsDeleted);
        b.HasOne(x => x.User).WithMany(u => u.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Role).WithMany(r => r.UserRoles).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique();
    }
}

public class ApprovalRequestConfig : IEntityTypeConfiguration<ApprovalRequest>
{
    public void Configure(EntityTypeBuilder<ApprovalRequest> b)
    {
        b.ToTable("ApprovalRequests");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.RequestNumber).HasMaxLength(40).IsRequired();
        b.Property(x => x.Quantity).HasColumnType("decimal(18,3)");
        b.Property(x => x.Justification).HasMaxLength(1000);
        b.HasIndex(x => new { x.CompanyId, x.RequestNumber }).IsUnique();
        b.HasIndex(x => new { x.CompanyId, x.Status });
    }
}

public class ApprovalActionConfig : IEntityTypeConfiguration<ApprovalAction>
{
    public void Configure(EntityTypeBuilder<ApprovalAction> b)
    {
        b.ToTable("ApprovalActions");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.Comment).HasMaxLength(1000);
        b.HasOne(x => x.ApprovalRequest).WithMany(r => r.Actions).HasForeignKey(x => x.ApprovalRequestId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class OtpRequestConfig : IEntityTypeConfiguration<OtpRequest>
{
    public void Configure(EntityTypeBuilder<OtpRequest> b)
    {
        b.ToTable("OtpRequests");
        b.Property(x => x.Destination).HasMaxLength(200).IsRequired();
        b.Property(x => x.CodeHash).HasMaxLength(128).IsRequired();
        b.HasIndex(x => new { x.UserId, x.ExpiresAtUtc });
    }
}

public class NotificationConfig : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable("Notifications");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.Recipient).HasMaxLength(200).IsRequired();
        b.Property(x => x.Subject).HasMaxLength(250);
        b.Property(x => x.Body).HasMaxLength(2000);
        b.Property(x => x.Error).HasMaxLength(1000);
    }
}

public class AuditLogConfig : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("AuditLogs");
        b.Property(x => x.EntityName).HasMaxLength(128).IsRequired();
        b.Property(x => x.EntityId).HasMaxLength(64);
        b.Property(x => x.IpAddress).HasMaxLength(64);
        b.HasIndex(x => new { x.CompanyId, x.TimestampUtc });
        b.HasIndex(x => new { x.EntityName, x.EntityId });
    }
}

public class AttachmentConfig : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> b)
    {
        b.ToTable("Attachments");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.EntityName).HasMaxLength(128).IsRequired();
        b.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        b.Property(x => x.StoredPath).HasMaxLength(500).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(128);
        b.HasIndex(x => new { x.CompanyId, x.EntityName, x.EntityId });
    }
}
