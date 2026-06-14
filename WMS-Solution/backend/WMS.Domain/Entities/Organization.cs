using WMS.Domain.Common;

namespace WMS.Domain.Entities;

/// <summary>The tenant root. Every tenant-scoped entity points at a Company.</summary>
public class Company : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? TaxNumber { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Building> Buildings { get; set; } = new List<Building>();
    public ICollection<Department> Departments { get; set; } = new List<Department>();
    public ICollection<Warehouse> Warehouses { get; set; } = new List<Warehouse>();
}

public class Building : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Address { get; set; }

    public Company? Company { get; set; }
    public ICollection<Warehouse> Warehouses { get; set; } = new List<Warehouse>();
}

public class Department : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid? BuildingId { get; set; }

    public Company? Company { get; set; }
    public Building? Building { get; set; }
    public ICollection<Section> Sections { get; set; } = new List<Section>();
}

public class Section : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }

    public Company? Company { get; set; }
    public Department? Department { get; set; }
}

public class Warehouse : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid? BuildingId { get; set; }
    public bool IsActive { get; set; } = true;

    public Company? Company { get; set; }
    public Building? Building { get; set; }
    public ICollection<StockLevel> StockLevels { get; set; } = new List<StockLevel>();
}
