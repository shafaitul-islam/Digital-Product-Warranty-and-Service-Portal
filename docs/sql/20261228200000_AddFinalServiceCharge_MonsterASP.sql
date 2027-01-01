/*
  DWS deployment migration
  Adds the final service charge after staff completion.
  Existing positive service estimates become the initial final charge so that
  the previously deployed workflow does not unexpectedly create new balances.

  Expected latest hosted migration:
  20261228170000_AddPhysicalDamageToServiceRequests

  This script is transactional and stops when migration history and schema disagree.
  Run only against the backed-up DWS database.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @MigrationId nvarchar(150) = N'20261228200000_AddFinalServiceCharge';
DECLARE @ExpectedLatestMigrationId nvarchar(150) = N'20261228170000_AddPhysicalDamageToServiceRequests';
DECLARE @LatestMigrationId nvarchar(150);
DECLARE @HasColumn bit;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    BEGIN
        THROW 51200, 'EF migrations history table was not found. No changes were made.', 1;
    END;

    IF OBJECT_ID(N'dbo.ServiceRequests', N'U') IS NULL
    BEGIN
        THROW 51201, 'dbo.ServiceRequests was not found. No changes were made.', 1;
    END;

    IF COL_LENGTH(N'dbo.ServiceRequests', N'ServiceCharge') IS NULL
    BEGIN
        THROW 51202, 'ServiceCharge is missing. Apply AddServicePayments before this migration.', 1;
    END;

    IF COL_LENGTH(N'dbo.ServiceRequests', N'IsPhysicalDamage') IS NULL
    BEGIN
        THROW 51203, 'IsPhysicalDamage is missing. Apply AddPhysicalDamageToServiceRequests before this migration.', 1;
    END;

    SET @HasColumn = CASE
        WHEN COL_LENGTH(N'dbo.ServiceRequests', N'FinalServiceCharge') IS NOT NULL
        THEN 1 ELSE 0 END;

    IF EXISTS (
        SELECT 1 FROM dbo.__EFMigrationsHistory
        WHERE MigrationId = @MigrationId
    )
    BEGIN
        IF @HasColumn = 0
        BEGIN
            THROW 51204, 'Migration history says the final-charge migration is applied, but the column is missing. Inspect the database.', 1;
        END;

        IF NOT EXISTS (
            SELECT 1
            FROM sys.columns AS c
            INNER JOIN sys.types AS t ON t.user_type_id = c.user_type_id
            WHERE c.object_id = OBJECT_ID(N'dbo.ServiceRequests')
              AND c.name = N'FinalServiceCharge'
              AND t.name = N'decimal'
              AND c.precision = 18
              AND c.scale = 2
              AND c.is_nullable = 1
        )
        BEGIN
            THROW 51205, 'FinalServiceCharge exists but its type/nullability differs from the expected schema. Inspect the database.', 1;
        END;

        PRINT 'Already applied: AddFinalServiceCharge and its column are present.';
    END
    ELSE
    BEGIN
        IF @HasColumn = 1
        BEGIN
            THROW 51206, 'FinalServiceCharge exists without its migration-history row. Inspect the database; no changes were made.', 1;
        END;

        SELECT TOP (1) @LatestMigrationId = MigrationId
        FROM dbo.__EFMigrationsHistory
        ORDER BY MigrationId DESC;

        IF ISNULL(@LatestMigrationId, N'') <> @ExpectedLatestMigrationId
        BEGIN
            THROW 51207, 'The latest migration is not AddPhysicalDamageToServiceRequests. Apply migrations in order and inspect the database.', 1;
        END;

        ALTER TABLE dbo.ServiceRequests
            ADD FinalServiceCharge decimal(18,2) NULL;

        UPDATE dbo.ServiceRequests
        SET FinalServiceCharge = ServiceCharge
        WHERE FinalServiceCharge IS NULL
          AND ServiceCharge > 0;

        INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
        VALUES (@MigrationId, N'10.0.16');

        PRINT 'Applied: AddFinalServiceCharge.';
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
WHERE MigrationId = N'20261228200000_AddFinalServiceCharge';

SELECT
    c.name AS ColumnName,
    TYPE_NAME(c.user_type_id) AS DataType,
    c.precision AS NumericPrecision,
    c.scale AS NumericScale,
    c.is_nullable AS IsNullable
FROM sys.columns AS c
WHERE c.object_id = OBJECT_ID(N'dbo.ServiceRequests')
  AND c.name = N'FinalServiceCharge';
