-- Purpose: Creates the SQL Server tables, links and indexes used by DWS.
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    -- Stores the EF Core migration versions applied to this database.
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
-- Stores the role names used for access control.
CREATE TABLE [AspNetRoles] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);

-- Stores account details for admins, customers, and service staff.

CREATE TABLE [AspNetUsers] (
    [Id] int NOT NULL IDENTITY,
    [FullName] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);

-- Stores product brand names and details.

CREATE TABLE [Brands] (
    [BrandId] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Brands] PRIMARY KEY ([BrandId])
);

-- Stores product categories.

CREATE TABLE [Categories] (
    [CategoryId] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY ([CategoryId])
);

-- Stores extra access details linked to each role.

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] int NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);

-- Stores extra details linked to each user account.

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- Stores sign-in details from external login providers.

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] int NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- Links each user account to its roles.

CREATE TABLE [AspNetUserRoles] (
    [UserId] int NOT NULL,
    [RoleId] int NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- Stores sign-in and security tokens for users.

CREATE TABLE [AspNetUserTokens] (
    [UserId] int NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);

-- Stores messages sent to users inside the portal.

CREATE TABLE [Notifications] (
    [NotificationId] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [Title] nvarchar(150) NOT NULL,
    [Message] nvarchar(2000) NOT NULL,
    [IsRead] bit NOT NULL DEFAULT CAST(0 AS bit),
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([NotificationId]),
    CONSTRAINT [FK_Notifications_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
);

-- Stores the products that customers can register.

CREATE TABLE [Products] (
    [ProductId] int NOT NULL IDENTITY,
    [Name] nvarchar(150) NOT NULL,
    [ModelNumber] nvarchar(100) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [BrandId] int NOT NULL,
    [CategoryId] int NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Products] PRIMARY KEY ([ProductId]),
    CONSTRAINT [FK_Products_Brands_BrandId] FOREIGN KEY ([BrandId]) REFERENCES [Brands] ([BrandId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Products_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([CategoryId]) ON DELETE NO ACTION
);

-- Stores product details submitted by customers for approval.

CREATE TABLE [ProductRegistrations] (
    [ProductRegistrationId] int NOT NULL IDENTITY,
    [ProductId] int NOT NULL,
    [CustomerId] int NOT NULL,
    [SerialNumber] nvarchar(100) NOT NULL,
    [PurchaseDate] date NOT NULL,
    [RegistrationDate] datetime2 NOT NULL,
    [Status] int NOT NULL DEFAULT 1,
    [InvoiceImagePath] nvarchar(500) NULL,
    [ReviewedById] int NULL,
    [ReviewedAt] datetime2 NULL,
    [AdminRemarks] nvarchar(1000) NULL,
    CONSTRAINT [PK_ProductRegistrations] PRIMARY KEY ([ProductRegistrationId]),
    CONSTRAINT [FK_ProductRegistrations_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ProductRegistrations_AspNetUsers_ReviewedById] FOREIGN KEY ([ReviewedById]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ProductRegistrations_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([ProductId])
);

-- Stores repair or service requests from customers.

CREATE TABLE [ServiceRequests] (
    [ServiceRequestId] int NOT NULL IDENTITY,
    [ProductRegistrationId] int NOT NULL,
    [IssueTitle] nvarchar(150) NOT NULL,
    [IssueDescription] nvarchar(2000) NOT NULL,
    [RequestDate] datetime2 NOT NULL,
    [Status] int NOT NULL DEFAULT 1,
    [IsPhysicalDamage] bit NOT NULL DEFAULT CAST(0 AS bit),
    [ServiceCharge] decimal(18,2) NOT NULL DEFAULT 0,
    [FinalServiceCharge] decimal(18,2) NULL,
    [CustomerNotes] nvarchar(1000) NULL,
    [AssignedStaffId] int NULL,
    [AssignedById] int NULL,
    [AssignedAt] datetime2 NULL,
    [CompletedAt] datetime2 NULL,
    [StaffNotes] nvarchar(2000) NULL,
    [AdminRemarks] nvarchar(1000) NULL,
    CONSTRAINT [PK_ServiceRequests] PRIMARY KEY ([ServiceRequestId]),
    CONSTRAINT [FK_ServiceRequests_AspNetUsers_AssignedById] FOREIGN KEY ([AssignedById]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ServiceRequests_AspNetUsers_AssignedStaffId] FOREIGN KEY ([AssignedStaffId]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ServiceRequests_ProductRegistrations_ProductRegistrationId] FOREIGN KEY ([ProductRegistrationId]) REFERENCES [ProductRegistrations] ([ProductRegistrationId])
);

-- Stores each online or cash payment attempt for a service request.
CREATE TABLE [Payments] (
    [PaymentId] int NOT NULL IDENTITY,
    [ServiceRequestId] int NOT NULL,
    [CustomerId] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Currency] nvarchar(3) NOT NULL,
    [TransactionId] nvarchar(30) NOT NULL,
    [SessionKey] nvarchar(100) NULL,
    [GatewayPageUrl] nvarchar(500) NULL,
    [ValidationId] nvarchar(100) NULL,
    [BankTransactionId] nvarchar(100) NULL,
    [CardType] nvarchar(100) NULL,
    [GatewayStatus] nvarchar(30) NULL,
    [Status] int NOT NULL DEFAULT 1,
    [CreatedAt] datetime2 NOT NULL,
    [PaidAt] datetime2 NULL,
    CONSTRAINT [PK_Payments] PRIMARY KEY ([PaymentId]),
    CONSTRAINT [FK_Payments_AspNetUsers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Payments_ServiceRequests_ServiceRequestId] FOREIGN KEY ([ServiceRequestId]) REFERENCES [ServiceRequests] ([ServiceRequestId]) ON DELETE NO ACTION
);

-- Stores warranty dates and QR code details for approved products.

CREATE TABLE [Warranties] (
    [WarrantyId] int NOT NULL IDENTITY,
    [ProductRegistrationId] int NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NOT NULL,
    [DurationInMonths] int NOT NULL,
    [QrCodeToken] nvarchar(32) NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Warranties] PRIMARY KEY ([WarrantyId]),
    CONSTRAINT [FK_Warranties_ProductRegistrations_ProductRegistrationId] FOREIGN KEY ([ProductRegistrationId]) REFERENCES [ProductRegistrations] ([ProductRegistrationId])
);

-- Stores each status change made to a service request.

CREATE TABLE [ServiceHistories] (
    [ServiceHistoryId] int NOT NULL IDENTITY,
    [ServiceRequestId] int NOT NULL,
    [PreviousStatus] int NULL,
    [NewStatus] int NOT NULL,
    [UpdatedById] int NULL,
    [Remarks] nvarchar(1000) NULL,
    [UpdatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ServiceHistories] PRIMARY KEY ([ServiceHistoryId]),
    CONSTRAINT [FK_ServiceHistories_AspNetUsers_UpdatedById] FOREIGN KEY ([UpdatedById]) REFERENCES [AspNetUsers] ([Id]),
    CONSTRAINT [FK_ServiceHistories_ServiceRequests_ServiceRequestId] FOREIGN KEY ([ServiceRequestId]) REFERENCES [ServiceRequests] ([ServiceRequestId])
);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);

-- Prevents duplicate values and helps searches.

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;

-- Adds an index to make data searches faster.

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);

-- Adds an index to make data searches faster.

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);

-- Prevents duplicate values and helps searches.

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;

-- Prevents duplicate values and helps searches.

CREATE UNIQUE INDEX [IX_Brands_Name] ON [Brands] ([Name]);

-- Prevents duplicate values and helps searches.

CREATE UNIQUE INDEX [IX_Categories_Name] ON [Categories] ([Name]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_Notifications_UserId_IsRead] ON [Notifications] ([UserId], [IsRead]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_ProductRegistrations_CustomerId] ON [ProductRegistrations] ([CustomerId]);

-- Prevents duplicate values and helps searches.

CREATE UNIQUE INDEX [IX_ProductRegistrations_ProductId_SerialNumber] ON [ProductRegistrations] ([ProductId], [SerialNumber]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_ProductRegistrations_ReviewedById] ON [ProductRegistrations] ([ReviewedById]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_Products_BrandId] ON [Products] ([BrandId]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_Products_CategoryId] ON [Products] ([CategoryId]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_ServiceHistories_ServiceRequestId] ON [ServiceHistories] ([ServiceRequestId]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_ServiceHistories_UpdatedById] ON [ServiceHistories] ([UpdatedById]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_Payments_CustomerId] ON [Payments] ([CustomerId]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_Payments_ServiceRequestId] ON [Payments] ([ServiceRequestId]);

-- Allows only one pending payment attempt for each service request.
CREATE UNIQUE INDEX [IX_Payments_ServiceRequestId_Pending]
    ON [Payments] ([ServiceRequestId])
    WHERE [Status] = 1;

-- Prevents duplicate transaction IDs.

CREATE UNIQUE INDEX [IX_Payments_TransactionId] ON [Payments] ([TransactionId]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_ServiceRequests_AssignedById] ON [ServiceRequests] ([AssignedById]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_ServiceRequests_AssignedStaffId] ON [ServiceRequests] ([AssignedStaffId]);

-- Adds an index to make data searches faster.

CREATE INDEX [IX_ServiceRequests_ProductRegistrationId] ON [ServiceRequests] ([ProductRegistrationId]);

-- Prevents duplicate values and helps searches.

CREATE UNIQUE INDEX [IX_Warranties_ProductRegistrationId] ON [Warranties] ([ProductRegistrationId]);

-- Prevents duplicate values and helps searches.

CREATE UNIQUE INDEX [IX_Warranties_QrCodeToken] ON [Warranties] ([QrCodeToken]);

-- Records every EF Core migration represented by this complete database setup.
INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES
    (N'20261124121719_SeedCourses', N'10.0.14'),
    (N'20261220160000_AddServicePayments', N'10.0.14'),
    (N'20261228170000_AddPhysicalDamageToServiceRequests', N'10.0.16'),
    (N'20261228200000_AddFinalServiceCharge', N'10.0.16'),
    (N'20270101000000_EnforceSinglePendingPaymentPerRequest', N'10.0.16');

COMMIT;
GO

