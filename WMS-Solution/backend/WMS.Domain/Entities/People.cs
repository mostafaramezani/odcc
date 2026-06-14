using WMS.Domain.Common;

namespace WMS.Domain.Entities;

/// <summary>A person in the organization. Distinct from the authentication User.</summary>
public class Employee : TenantEntity
{
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? SectionId { get; set; }
    public bool IsActive { get; set; } = true;

    public string FullName => $"{FirstName} {LastName}".Trim();

    public Company? Company { get; set; }
    public Department? Department { get; set; }
    public Section? Section { get; set; }
    public User? User { get; set; }
}

/// <summary>Authentication entity only. OTP-based login; no password.</summary>
public class User : TenantEntity
{
    public Guid EmployeeId { get; set; }
    public string? MobileNumber { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginUtc { get; set; }

    public Employee? Employee { get; set; }
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

public class Role : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    /// <summary>System roles cannot be deleted (e.g. Admin, Approver, Operator).</summary>
    public bool IsSystem { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

public class UserRole : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
    public User? User { get; set; }
    public Role? Role { get; set; }
}
