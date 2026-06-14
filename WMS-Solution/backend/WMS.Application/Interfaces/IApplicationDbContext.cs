using Microsoft.EntityFrameworkCore;
using WMS.Domain.Entities;

namespace WMS.Application.Interfaces;

/// <summary>Abstraction over the EF Core DbContext so the Application layer stays persistence-agnostic.</summary>
public interface IApplicationDbContext
{
    DbSet<Company> Companies { get; }
    DbSet<Building> Buildings { get; }
    DbSet<Department> Departments { get; }
    DbSet<Section> Sections { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<Item> Items { get; }
    DbSet<StockLevel> StockLevels { get; }
    DbSet<InventoryTransaction> InventoryTransactions { get; }
    DbSet<AssetInstance> AssetInstances { get; }
    DbSet<Employee> Employees { get; }
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<ApprovalRequest> ApprovalRequests { get; }
    DbSet<ApprovalAction> ApprovalActions { get; }
    DbSet<OtpRequest> OtpRequests { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<Attachment> Attachments { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
