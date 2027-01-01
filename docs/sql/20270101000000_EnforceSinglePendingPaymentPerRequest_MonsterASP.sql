/*
  DWS deployment migration
  Enforces one pending payment attempt per service request.

  Expected latest hosted migration:
  20261228200000_AddFinalServiceCharge

  The script stops if duplicate pending rows already exist. Resolve those
  attempts manually before retrying; it never deletes payment history.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @MigrationId nvarchar(150) = N'20270101000000_EnforceSinglePendingPaymentPerRequest';
DECLARE @ExpectedLatestMigrationId nvarchar(150) = N'20261228200000_AddFinalServiceCharge';
DECLARE @LatestMigrationId nvarchar(150);
DECLARE @HasIndex bit;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    BEGIN
        THROW 51400, 'EF migrations history table was not found. No changes were made.', 1;
    END;

    IF OBJECT_ID(N'dbo.Payments', N'U') IS NULL
    BEGIN
        THROW 51401, 'dbo.Payments was not found. Apply the payment migration before this migration.', 1;
    END;

    IF COL_LENGTH(N'dbo.Payments', N'ServiceRequestId') IS NULL OR
       COL_LENGTH(N'dbo.Payments', N'Status') IS NULL
    BEGIN
        THROW 51402, 'The Payments table does not contain the expected columns. No changes were made.', 1;
    END;

    SET @HasIndex = CASE
        WHEN EXISTS (
            SELECT 1
            FROM sys.indexes
            WHERE object_id = OBJECT_ID(N'dbo.Payments')
              AND name = N'IX_Payments_ServiceRequestId_Pending'
              AND is_unique = 1
              AND has_filter = 1
        ) THEN 1 ELSE 0 END;

    IF EXISTS (
        SELECT 1 FROM dbo.__EFMigrationsHistory
        WHERE MigrationId = @MigrationId
    )
    BEGIN
        IF @HasIndex = 0
        BEGIN
            THROW 51403, 'Migration history says the pending-payment index is applied, but the unique filtered index is missing. Inspect the database.', 1;
        END;

        PRINT 'Already applied: one pending payment per service request is enforced.';
    END
    ELSE
    BEGIN
        IF @HasIndex = 1
        BEGIN
            THROW 51404, 'The pending-payment index exists without its migration-history row. Inspect the database; no changes were made.', 1;
        END;

        SELECT TOP (1) @LatestMigrationId = MigrationId
        FROM dbo.__EFMigrationsHistory
        ORDER BY MigrationId DESC;

        IF ISNULL(@LatestMigrationId, N'') <> @ExpectedLatestMigrationId
        BEGIN
            THROW 51405, 'The latest migration is not AddFinalServiceCharge. Apply migrations in order and inspect the database.', 1;
        END;

        IF EXISTS (
            SELECT ServiceRequestId
            FROM dbo.Payments
            WHERE Status = 1
            GROUP BY ServiceRequestId
            HAVING COUNT_BIG(*) > 1
        )
        BEGIN
            SELECT ServiceRequestId, COUNT_BIG(*) AS PendingPaymentCount
            FROM dbo.Payments
            WHERE Status = 1
            GROUP BY ServiceRequestId
            HAVING COUNT_BIG(*) > 1;

            THROW 51406, 'Duplicate pending payments exist. Review and resolve them without deleting payment history, then retry this migration.', 1;
        END;

        CREATE UNIQUE INDEX IX_Payments_ServiceRequestId_Pending
            ON dbo.Payments (ServiceRequestId)
            WHERE Status = 1;

        INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
        VALUES (@MigrationId, N'10.0.16');

        PRINT 'Applied: EnforceSinglePendingPaymentPerRequest.';
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;

SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
WHERE MigrationId = N'20270101000000_EnforceSinglePendingPaymentPerRequest';

SELECT
    i.name AS IndexName,
    i.is_unique AS IsUnique,
    i.has_filter AS HasFilter,
    i.filter_definition AS FilterDefinition
FROM sys.indexes AS i
WHERE i.object_id = OBJECT_ID(N'dbo.Payments')
  AND i.name = N'IX_Payments_ServiceRequestId_Pending';
