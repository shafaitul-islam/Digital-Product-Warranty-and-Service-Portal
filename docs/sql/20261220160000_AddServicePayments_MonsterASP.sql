/*
  DWS Service Payments migration for the existing MonsterASP SQL Server database.

  Source EF migration: 20261220160000_AddServicePayments
  Expected latest hosted migration: 20261111134538_InitialCreate
  EF Core ProductVersion: 10.0.14

  This script is guarded and transactional:
  - It does nothing when the migration and required schema already exist.
  - It stops if only part of the payment schema exists.
  - It stops if the hosted migration history differs from the observed baseline.
  - It adds ServiceCharge, the complete Payments table, indexes and foreign keys.

  Run only against the DWS database (db90405), after retaining your backup.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @MigrationId nvarchar(150) = N'20261220160000_AddServicePayments';
DECLARE @ExpectedLatestMigrationId nvarchar(150) = N'20261111134538_InitialCreate';
DECLARE @LatestMigrationId nvarchar(150);
DECLARE @HasPayments bit;
DECLARE @HasServiceCharge bit;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
        THROW 51000, 'EF migrations history table was not found. Stop and confirm the target database.', 1;

    IF OBJECT_ID(N'dbo.ServiceRequests', N'U') IS NULL
        THROW 51001, 'dbo.ServiceRequests was not found. Stop and confirm the target database.', 1;

    IF OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NULL
        THROW 51002, 'dbo.AspNetUsers was not found. Stop and confirm the target database.', 1;

    IF NOT EXISTS (
        SELECT 1
        FROM sys.columns AS c
        INNER JOIN sys.types AS t ON t.user_type_id = c.user_type_id
        WHERE c.object_id = OBJECT_ID(N'dbo.AspNetUsers')
          AND c.name = N'Id'
          AND t.name = N'int'
    )
        THROW 51006, 'dbo.AspNetUsers.Id is not int as required by the DWS payment model. No changes were made.', 1;

    IF NOT EXISTS (
        SELECT 1
        FROM sys.columns AS c
        INNER JOIN sys.types AS t ON t.user_type_id = c.user_type_id
        WHERE c.object_id = OBJECT_ID(N'dbo.ServiceRequests')
          AND c.name = N'ServiceRequestId'
          AND t.name = N'int'
    )
        THROW 51007, 'dbo.ServiceRequests.ServiceRequestId is not int as required by the DWS payment model. No changes were made.', 1;

    SET @HasPayments = CASE
        WHEN OBJECT_ID(N'dbo.Payments', N'U') IS NOT NULL THEN 1 ELSE 0 END;
    SET @HasServiceCharge = CASE
        WHEN COL_LENGTH(N'dbo.ServiceRequests', N'ServiceCharge') IS NOT NULL THEN 1 ELSE 0 END;

    IF EXISTS (
        SELECT 1
        FROM dbo.__EFMigrationsHistory
        WHERE MigrationId = @MigrationId
    )
    BEGIN
        IF @HasPayments = 1 AND @HasServiceCharge = 1
        BEGIN
            PRINT 'Already applied: AddServicePayments migration and required schema are present.';
        END
        ELSE
        BEGIN
            THROW 51003, 'Migration history says AddServicePayments is applied, but its schema is incomplete. Do not rerun this script; inspect the database first.', 1;
        END
    END
    ELSE
    BEGIN
        IF @HasPayments = 1 OR @HasServiceCharge = 1
            THROW 51004, 'Partial payment schema found without the migration history row. No changes were made; inspect the database first.', 1;

        SELECT TOP (1) @LatestMigrationId = MigrationId
        FROM dbo.__EFMigrationsHistory
        ORDER BY MigrationId DESC;

        IF ISNULL(@LatestMigrationId, N'') <> @ExpectedLatestMigrationId
            THROW 51005, 'The latest applied migration differs from the observed hosted baseline. No changes were made; inspect __EFMigrationsHistory first.', 1;

        /* Existing requests start with a zero service charge. */
        ALTER TABLE dbo.ServiceRequests
            ADD ServiceCharge decimal(18,2) NOT NULL
                CONSTRAINT DF_ServiceRequests_ServiceCharge_AddServicePayments DEFAULT (0.0);

        /* Store each SSLCOMMERZ payment attempt and its validation metadata. */
        CREATE TABLE dbo.Payments
        (
            PaymentId int IDENTITY(1,1) NOT NULL,
            ServiceRequestId int NOT NULL,
            CustomerId int NOT NULL,
            Amount decimal(18,2) NOT NULL,
            Currency nvarchar(3) NOT NULL,
            TransactionId nvarchar(30) NOT NULL,
            SessionKey nvarchar(100) NULL,
            GatewayPageUrl nvarchar(500) NULL,
            ValidationId nvarchar(100) NULL,
            BankTransactionId nvarchar(100) NULL,
            CardType nvarchar(100) NULL,
            GatewayStatus nvarchar(30) NULL,
            Status int NOT NULL
                CONSTRAINT DF_Payments_Status_AddServicePayments DEFAULT (1),
            CreatedAt datetime2 NOT NULL,
            PaidAt datetime2 NULL,
            CONSTRAINT PK_Payments PRIMARY KEY (PaymentId),
            CONSTRAINT FK_Payments_AspNetUsers_CustomerId
                FOREIGN KEY (CustomerId) REFERENCES dbo.AspNetUsers (Id) ON DELETE NO ACTION,
            CONSTRAINT FK_Payments_ServiceRequests_ServiceRequestId
                FOREIGN KEY (ServiceRequestId) REFERENCES dbo.ServiceRequests (ServiceRequestId) ON DELETE NO ACTION
        );

        CREATE INDEX IX_Payments_CustomerId
            ON dbo.Payments (CustomerId);

        CREATE INDEX IX_Payments_ServiceRequestId
            ON dbo.Payments (ServiceRequestId);

        CREATE UNIQUE INDEX IX_Payments_TransactionId
            ON dbo.Payments (TransactionId);

        INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
        VALUES (@MigrationId, N'10.0.14');

        PRINT 'Applied: AddServicePayments migration.';
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;

/* Verify the result after execution. */
SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
WHERE MigrationId = N'20261220160000_AddServicePayments';

SELECT
    OBJECT_ID(N'dbo.Payments', N'U') AS PaymentsTableObjectId,
    COL_LENGTH(N'dbo.ServiceRequests', N'ServiceCharge') AS ServiceChargeColumnLength;

SELECT
    c.name AS PaymentsColumn,
    TYPE_NAME(c.user_type_id) AS DataType,
    c.max_length AS MaxLength,
    c.is_nullable AS IsNullable
FROM sys.columns AS c
WHERE c.object_id = OBJECT_ID(N'dbo.Payments')
ORDER BY c.column_id;
