/* ============================================================================
   WMS — SQL Server 2022 schema (manual provisioning).
   The API also applies this automatically via EF Core migrations on startup
   (Database.Migrate()). Use this script only if you provision the DB by hand.
   Keep in sync with backend/WMS.Infrastructure/Migrations/SchemaSql.cs
   ============================================================================ */

IF DB_ID('WmsDb') IS NULL CREATE DATABASE [WmsDb];
GO
USE [WmsDb];
GO

IF OBJECT_ID('dbo.Companies') IS NOT NULL
BEGIN
    PRINT 'Schema already present; aborting.';
    RETURN;
END
GO

CREATE TABLE [Companies] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Companies] PRIMARY KEY,
    [Name] nvarchar(200) NOT NULL, [Code] nvarchar(50) NOT NULL,
    [TaxNumber] nvarchar(max) NULL, [Address] nvarchar(max) NULL, [Phone] nvarchar(max) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL
);
CREATE UNIQUE INDEX [IX_Companies_Code] ON [Companies] ([Code]);

CREATE TABLE [Buildings] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Buildings] PRIMARY KEY,
    [Name] nvarchar(200) NOT NULL, [Code] nvarchar(50) NOT NULL, [Address] nvarchar(max) NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL,
    CONSTRAINT [FK_Buildings_Companies] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id])
);
CREATE UNIQUE INDEX [IX_Buildings_CompanyId_Code] ON [Buildings] ([CompanyId], [Code]);

CREATE TABLE [Departments] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Departments] PRIMARY KEY,
    [Name] nvarchar(200) NOT NULL, [Code] nvarchar(50) NOT NULL, [BuildingId] uniqueidentifier NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL,
    CONSTRAINT [FK_Departments_Companies] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id]),
    CONSTRAINT [FK_Departments_Buildings] FOREIGN KEY ([BuildingId]) REFERENCES [Buildings] ([Id])
);
CREATE UNIQUE INDEX [IX_Departments_CompanyId_Code] ON [Departments] ([CompanyId], [Code]);

CREATE TABLE [Sections] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Sections] PRIMARY KEY,
    [Name] nvarchar(200) NOT NULL, [Code] nvarchar(50) NOT NULL, [DepartmentId] uniqueidentifier NOT NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL,
    CONSTRAINT [FK_Sections_Departments] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id])
);
CREATE UNIQUE INDEX [IX_Sections_CompanyId_Code] ON [Sections] ([CompanyId], [Code]);

CREATE TABLE [Warehouses] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Warehouses] PRIMARY KEY,
    [Name] nvarchar(200) NOT NULL, [Code] nvarchar(50) NOT NULL, [BuildingId] uniqueidentifier NULL, [IsActive] bit NOT NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL,
    CONSTRAINT [FK_Warehouses_Companies] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id]),
    CONSTRAINT [FK_Warehouses_Buildings] FOREIGN KEY ([BuildingId]) REFERENCES [Buildings] ([Id])
);
CREATE UNIQUE INDEX [IX_Warehouses_CompanyId_Code] ON [Warehouses] ([CompanyId], [Code]);

CREATE TABLE [Items] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Items] PRIMARY KEY,
    [Sku] nvarchar(64) NOT NULL, [Name] nvarchar(250) NOT NULL, [Description] nvarchar(max) NULL,
    [ItemType] int NOT NULL, [Unit] nvarchar(16) NULL,
    [ReorderPoint] decimal(18,3) NOT NULL, [MinimumStock] decimal(18,3) NOT NULL,
    [Barcode] nvarchar(64) NULL, [QrCodePayload] nvarchar(256) NULL, [IsActive] bit NOT NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL,
    CONSTRAINT [FK_Items_Companies] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id])
);
CREATE UNIQUE INDEX [IX_Items_CompanyId_Sku] ON [Items] ([CompanyId], [Sku]);

CREATE TABLE [StockLevels] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_StockLevels] PRIMARY KEY,
    [ItemId] uniqueidentifier NOT NULL, [WarehouseId] uniqueidentifier NOT NULL, [Quantity] decimal(18,3) NOT NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL,
    CONSTRAINT [FK_StockLevels_Items] FOREIGN KEY ([ItemId]) REFERENCES [Items] ([Id]),
    CONSTRAINT [FK_StockLevels_Warehouses] FOREIGN KEY ([WarehouseId]) REFERENCES [Warehouses] ([Id]),
    CONSTRAINT [CK_StockLevel_NonNegative] CHECK ([Quantity] >= 0)
);
CREATE UNIQUE INDEX [IX_StockLevels_ItemId_WarehouseId] ON [StockLevels] ([ItemId], [WarehouseId]);

CREATE TABLE [InventoryTransactions] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_InventoryTransactions] PRIMARY KEY,
    [ItemId] uniqueidentifier NOT NULL, [WarehouseId] uniqueidentifier NOT NULL, [Type] int NOT NULL,
    [Quantity] decimal(18,3) NOT NULL, [ResultingBalance] decimal(18,3) NOT NULL,
    [RelatedWarehouseId] uniqueidentifier NULL, [AssetInstanceId] uniqueidentifier NULL, [ApprovalRequestId] uniqueidentifier NULL,
    [Reference] nvarchar(128) NULL, [Notes] nvarchar(1000) NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL,
    CONSTRAINT [FK_InventoryTransactions_Items] FOREIGN KEY ([ItemId]) REFERENCES [Items] ([Id]),
    CONSTRAINT [FK_InventoryTransactions_Warehouses] FOREIGN KEY ([WarehouseId]) REFERENCES [Warehouses] ([Id])
);
CREATE INDEX [IX_InventoryTransactions_CompanyId_ItemId_CreatedAtUtc] ON [InventoryTransactions] ([CompanyId], [ItemId], [CreatedAtUtc]);

CREATE TABLE [Employees] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Employees] PRIMARY KEY,
    [EmployeeCode] nvarchar(64) NOT NULL, [FirstName] nvarchar(100) NOT NULL, [LastName] nvarchar(100) NOT NULL,
    [MobileNumber] nvarchar(32) NULL, [Email] nvarchar(200) NULL,
    [DepartmentId] uniqueidentifier NULL, [SectionId] uniqueidentifier NULL, [IsActive] bit NOT NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL,
    CONSTRAINT [FK_Employees_Companies] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id]),
    CONSTRAINT [FK_Employees_Departments] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]),
    CONSTRAINT [FK_Employees_Sections] FOREIGN KEY ([SectionId]) REFERENCES [Sections] ([Id])
);
CREATE UNIQUE INDEX [IX_Employees_CompanyId_EmployeeCode] ON [Employees] ([CompanyId], [EmployeeCode]);

CREATE TABLE [AssetInstances] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_AssetInstances] PRIMARY KEY,
    [ItemId] uniqueidentifier NOT NULL, [SerialNumber] nvarchar(128) NOT NULL, [AssetTag] nvarchar(64) NOT NULL,
    [Barcode] nvarchar(64) NULL, [QrCodePayload] nvarchar(256) NULL, [State] int NOT NULL,
    [WarehouseId] uniqueidentifier NULL, [AssignedEmployeeId] uniqueidentifier NULL, [AssignedAtUtc] datetime2 NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL,
    CONSTRAINT [FK_AssetInstances_Items] FOREIGN KEY ([ItemId]) REFERENCES [Items] ([Id]),
    CONSTRAINT [FK_AssetInstances_Warehouses] FOREIGN KEY ([WarehouseId]) REFERENCES [Warehouses] ([Id]),
    CONSTRAINT [FK_AssetInstances_Employees] FOREIGN KEY ([AssignedEmployeeId]) REFERENCES [Employees] ([Id])
);
CREATE UNIQUE INDEX [IX_AssetInstances_CompanyId_SerialNumber] ON [AssetInstances] ([CompanyId], [SerialNumber]);
CREATE UNIQUE INDEX [IX_AssetInstances_CompanyId_AssetTag] ON [AssetInstances] ([CompanyId], [AssetTag]);

CREATE TABLE [Users] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Users] PRIMARY KEY,
    [EmployeeId] uniqueidentifier NOT NULL, [MobileNumber] nvarchar(32) NULL, [Email] nvarchar(200) NULL,
    [IsActive] bit NOT NULL, [LastLoginUtc] datetime2 NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL,
    CONSTRAINT [FK_Users_Employees] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id])
);
CREATE INDEX [IX_Users_CompanyId_MobileNumber] ON [Users] ([CompanyId], [MobileNumber]);
CREATE UNIQUE INDEX [IX_Users_EmployeeId] ON [Users] ([EmployeeId]);

CREATE TABLE [Roles] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Roles] PRIMARY KEY,
    [Name] nvarchar(64) NOT NULL, [Description] nvarchar(max) NULL, [IsSystem] bit NOT NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL
);
CREATE UNIQUE INDEX [IX_Roles_CompanyId_Name] ON [Roles] ([CompanyId], [Name]);

CREATE TABLE [UserRoles] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_UserRoles] PRIMARY KEY,
    [UserId] uniqueidentifier NOT NULL, [RoleId] uniqueidentifier NOT NULL,
    CONSTRAINT [FK_UserRoles_Users] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_UserRoles_Roles] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id])
);
CREATE UNIQUE INDEX [IX_UserRoles_UserId_RoleId] ON [UserRoles] ([UserId], [RoleId]);

CREATE TABLE [ApprovalRequests] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_ApprovalRequests] PRIMARY KEY,
    [RequestNumber] nvarchar(40) NOT NULL, [Type] int NOT NULL, [Status] int NOT NULL,
    [RequestedByUserId] uniqueidentifier NOT NULL, [ApproverUserId] uniqueidentifier NULL,
    [ItemId] uniqueidentifier NULL, [WarehouseId] uniqueidentifier NULL, [Quantity] decimal(18,3) NULL,
    [AssetInstanceId] uniqueidentifier NULL, [TargetEmployeeId] uniqueidentifier NULL, [Justification] nvarchar(1000) NULL,
    [DecidedAtUtc] datetime2 NULL, [ExecutedAtUtc] datetime2 NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL
);
CREATE UNIQUE INDEX [IX_ApprovalRequests_CompanyId_RequestNumber] ON [ApprovalRequests] ([CompanyId], [RequestNumber]);
CREATE INDEX [IX_ApprovalRequests_CompanyId_Status] ON [ApprovalRequests] ([CompanyId], [Status]);

CREATE TABLE [ApprovalActions] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_ApprovalActions] PRIMARY KEY,
    [ApprovalRequestId] uniqueidentifier NOT NULL, [ActorUserId] uniqueidentifier NOT NULL,
    [ActionType] int NOT NULL, [Comment] nvarchar(1000) NULL, [ActionAtUtc] datetime2 NOT NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL,
    CONSTRAINT [FK_ApprovalActions_ApprovalRequests] FOREIGN KEY ([ApprovalRequestId]) REFERENCES [ApprovalRequests] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [OtpRequests] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_OtpRequests] PRIMARY KEY,
    [CompanyId] uniqueidentifier NULL, [UserId] uniqueidentifier NULL, [Destination] nvarchar(200) NOT NULL,
    [Channel] int NOT NULL, [CodeHash] nvarchar(128) NOT NULL, [Purpose] int NOT NULL,
    [ExpiresAtUtc] datetime2 NOT NULL, [Attempts] int NOT NULL, [IsUsed] bit NOT NULL, [CreatedAtUtc] datetime2 NOT NULL
);
CREATE INDEX [IX_OtpRequests_UserId_ExpiresAtUtc] ON [OtpRequests] ([UserId], [ExpiresAtUtc]);

CREATE TABLE [Notifications] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Notifications] PRIMARY KEY,
    [Channel] int NOT NULL, [Recipient] nvarchar(200) NOT NULL, [Subject] nvarchar(250) NULL, [Body] nvarchar(2000) NOT NULL,
    [Status] int NOT NULL, [Error] nvarchar(1000) NULL, [SentAtUtc] datetime2 NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL
);

CREATE TABLE [AuditLogs] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_AuditLogs] PRIMARY KEY,
    [CompanyId] uniqueidentifier NULL, [UserId] uniqueidentifier NULL, [TimestampUtc] datetime2 NOT NULL,
    [EntityName] nvarchar(128) NOT NULL, [EntityId] nvarchar(64) NULL, [ActionType] int NOT NULL,
    [BeforeValue] nvarchar(max) NULL, [AfterValue] nvarchar(max) NULL, [IpAddress] nvarchar(64) NULL
);
CREATE INDEX [IX_AuditLogs_CompanyId_TimestampUtc] ON [AuditLogs] ([CompanyId], [TimestampUtc]);
CREATE INDEX [IX_AuditLogs_EntityName_EntityId] ON [AuditLogs] ([EntityName], [EntityId]);

CREATE TABLE [Attachments] (
    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Attachments] PRIMARY KEY,
    [EntityName] nvarchar(128) NOT NULL, [EntityId] uniqueidentifier NOT NULL,
    [FileName] nvarchar(260) NOT NULL, [StoredPath] nvarchar(500) NOT NULL, [ContentType] nvarchar(128) NULL, [SizeBytes] bigint NOT NULL,
    [CompanyId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL, [CreatedByUserId] uniqueidentifier NULL,
    [UpdatedAtUtc] datetime2 NULL, [UpdatedByUserId] uniqueidentifier NULL, [IsDeleted] bit NOT NULL
);
CREATE INDEX [IX_Attachments_CompanyId_EntityName_EntityId] ON [Attachments] ([CompanyId], [EntityName], [EntityId]);
GO

/* Register the migration so EF Core's Migrate() treats the schema as up to date. */
IF OBJECT_ID('dbo.__EFMigrationsHistory') IS NULL
CREATE TABLE [__EFMigrationsHistory] (
    [MigrationId] nvarchar(150) NOT NULL CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY,
    [ProductVersion] nvarchar(32) NOT NULL
);
GO
IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20260101000000_InitialCreate')
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES ('20260101000000_InitialCreate', '8.0.6');
GO

PRINT 'WMS schema created.';
GO
