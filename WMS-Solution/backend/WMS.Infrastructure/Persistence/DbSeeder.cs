using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WMS.Application.Common;
using WMS.Domain.Entities;
using WMS.Domain.Enums;

namespace WMS.Infrastructure.Persistence;

/// <summary>Seeds a demo tenant with roles, an admin user, warehouses and a couple of items.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(WmsDbContext db, ILogger logger, CancellationToken ct = default)
    {
        if (await db.Companies.IgnoreQueryFilters().AnyAsync(ct))
        {
            logger.LogInformation("Database already seeded; skipping.");
            return;
        }

        logger.LogInformation("Seeding demo data...");

        var company = new Company { Name = "Demo Logistics Co.", Code = "DEMO", IsActive = true };
        db.Companies.Add(company);

        var roles = Roles.All.Select(name => new Role
        {
            CompanyId = company.Id,
            Name = name,
            IsSystem = true,
            Description = $"{name} role"
        }).ToList();
        db.Roles.AddRange(roles);

        var building = new Building { CompanyId = company.Id, Name = "Head Office", Code = "HQ" };
        db.Buildings.Add(building);

        var dept = new Department { CompanyId = company.Id, Name = "Operations", Code = "OPS", BuildingId = building.Id };
        db.Departments.Add(dept);

        var section = new Section { CompanyId = company.Id, Name = "Warehouse Team", Code = "WHT", DepartmentId = dept.Id };
        db.Sections.Add(section);

        var mainWh = new Warehouse { CompanyId = company.Id, Name = "Main Warehouse", Code = "WH-MAIN", BuildingId = building.Id };
        var secondaryWh = new Warehouse { CompanyId = company.Id, Name = "Secondary Warehouse", Code = "WH-2", BuildingId = building.Id };
        db.Warehouses.AddRange(mainWh, secondaryWh);

        var adminEmployee = new Employee
        {
            CompanyId = company.Id,
            EmployeeCode = "EMP-0001",
            FirstName = "System",
            LastName = "Administrator",
            MobileNumber = "09120000000",
            Email = "admin@demo.local",
            DepartmentId = dept.Id,
            SectionId = section.Id
        };
        db.Employees.Add(adminEmployee);

        var adminUser = new User
        {
            CompanyId = company.Id,
            EmployeeId = adminEmployee.Id,
            MobileNumber = adminEmployee.MobileNumber,
            Email = adminEmployee.Email,
            IsActive = true
        };
        db.Users.Add(adminUser);

        // Admin user gets every role.
        foreach (var role in roles)
            db.UserRoles.Add(new UserRole { UserId = adminUser.Id, RoleId = role.Id });

        // Sample catalog.
        var consumable = new Item
        {
            CompanyId = company.Id, Sku = "CONS-PEN", Name = "Ballpoint Pen", ItemType = ItemType.Consumable,
            Unit = "EA", ReorderPoint = 50, MinimumStock = 20, Barcode = "ITM0000000001",
            QrCodePayload = "WMS:ITEM:SAMPLE:CONS-PEN"
        };
        var assetItem = new Item
        {
            CompanyId = company.Id, Sku = "AST-LAPTOP", Name = "Laptop", ItemType = ItemType.Asset,
            Unit = "EA", ReorderPoint = 2, MinimumStock = 1, Barcode = "ITM0000000002",
            QrCodePayload = "WMS:ITEM:SAMPLE:AST-LAPTOP"
        };
        db.Items.AddRange(consumable, assetItem);

        db.StockLevels.Add(new StockLevel { CompanyId = company.Id, ItemId = consumable.Id, WarehouseId = mainWh.Id, Quantity = 100 });

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seed complete. Admin employee code: EMP-0001, mobile: 09120000000");
    }
}
