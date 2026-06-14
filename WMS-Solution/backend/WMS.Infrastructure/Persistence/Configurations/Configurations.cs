using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WMS.Domain.Entities;

namespace WMS.Infrastructure.Persistence.Configurations;

public class CompanyConfig : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> b)
    {
        b.ToTable("Companies");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
    }
}

public class BuildingConfig : IEntityTypeConfiguration<Building>
{
    public void Configure(EntityTypeBuilder<Building> b)
    {
        b.ToTable("Buildings");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.HasOne(x => x.Company).WithMany(c => c.Buildings).HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
    }
}

public class DepartmentConfig : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> b)
    {
        b.ToTable("Departments");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.HasOne(x => x.Company).WithMany(c => c.Departments).HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Building).WithMany().HasForeignKey(x => x.BuildingId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
    }
}

public class SectionConfig : IEntityTypeConfiguration<Section>
{
    public void Configure(EntityTypeBuilder<Section> b)
    {
        b.ToTable("Sections");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.HasOne(x => x.Department).WithMany(d => d.Sections).HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
    }
}

public class WarehouseConfig : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> b)
    {
        b.ToTable("Warehouses");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.HasOne(x => x.Company).WithMany(c => c.Warehouses).HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Building).WithMany(bl => bl.Warehouses).HasForeignKey(x => x.BuildingId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
    }
}

public class ItemConfig : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> b)
    {
        b.ToTable("Items");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.Sku).HasMaxLength(64).IsRequired();
        b.Property(x => x.Name).HasMaxLength(250).IsRequired();
        b.Property(x => x.Unit).HasMaxLength(16);
        b.Property(x => x.ReorderPoint).HasColumnType("decimal(18,3)");
        b.Property(x => x.MinimumStock).HasColumnType("decimal(18,3)");
        b.Property(x => x.Barcode).HasMaxLength(64);
        b.Property(x => x.QrCodePayload).HasMaxLength(256);
        b.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.Sku }).IsUnique();
    }
}

public class StockLevelConfig : IEntityTypeConfiguration<StockLevel>
{
    public void Configure(EntityTypeBuilder<StockLevel> b)
    {
        b.ToTable("StockLevels");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.Quantity).HasColumnType("decimal(18,3)");
        b.HasOne(x => x.Item).WithMany(i => i.StockLevels).HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Warehouse).WithMany(w => w.StockLevels).HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ItemId, x.WarehouseId }).IsUnique();
        // DB-level guard for the no-negative-stock invariant.
        b.ToTable(t => t.HasCheckConstraint("CK_StockLevel_NonNegative", "[Quantity] >= 0"));
    }
}

public class InventoryTransactionConfig : IEntityTypeConfiguration<InventoryTransaction>
{
    public void Configure(EntityTypeBuilder<InventoryTransaction> b)
    {
        b.ToTable("InventoryTransactions");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.Quantity).HasColumnType("decimal(18,3)");
        b.Property(x => x.ResultingBalance).HasColumnType("decimal(18,3)");
        b.Property(x => x.Reference).HasMaxLength(128);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasOne(x => x.Item).WithMany(i => i.Transactions).HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.ItemId, x.CreatedAtUtc });
    }
}

public class AssetInstanceConfig : IEntityTypeConfiguration<AssetInstance>
{
    public void Configure(EntityTypeBuilder<AssetInstance> b)
    {
        b.ToTable("AssetInstances");
        b.HasQueryFilter(x => !x.IsDeleted);
        b.Property(x => x.SerialNumber).HasMaxLength(128).IsRequired();
        b.Property(x => x.AssetTag).HasMaxLength(64).IsRequired();
        b.Property(x => x.Barcode).HasMaxLength(64);
        b.Property(x => x.QrCodePayload).HasMaxLength(256);
        b.HasOne(x => x.Item).WithMany(i => i.AssetInstances).HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.AssignedEmployee).WithMany().HasForeignKey(x => x.AssignedEmployeeId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.SerialNumber }).IsUnique();
        b.HasIndex(x => new { x.CompanyId, x.AssetTag }).IsUnique();
    }
}
