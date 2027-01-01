/*
  DWS deployment migration
  Adds the physical-damage flag used by the warranty coverage workflow.

  Expected latest hosted migration:
  20261220160000_AddServicePayments

  This script is transactional and stops when migration history and schema disagree.
  Run only against the backed-up DWS database.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @MigrationId nvarchar(150) = N'20261228170000_AddPhysicalDamageToServiceRequests';
DECLARE @ExpectedLatestMigrationId nvarchar(150) = N'20261220160000_AddServicePayments';
DECLARE @LatestMigrationId nvarchar(150);
DECLARE @HasColumn bit;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    BEGIN
        THROW 51100, 'EF migrations history table was not found. No changes were made.', 1;
    END;

    IF OBJECT_ID(N'dbo.ServiceRequests', N'U') IS NULL
    BEGIN
        THROW 51101, 'dbo.ServiceRequests was not found. No changes were made.', 1;
    END;

    SET @HasColumn = CASE
        WHEN COL_LENGTH(N'dbo.ServiceRequests', N'IsPhysicalDamage') IS NOT NULL
        THEN 1 ELSE 0 END;

    IF EXISTS (
        SELECT 1 FROM dbo.__EFMigrationsHistory
        WHERE MigrationId = @MigrationId
    )
    BEGIN
        IF @HasColumn = 0
        BEGIN
            THROW 51102, 'Migration history says the physical-damage migration is applied, but the column is missing. Inspect the database.', 1;
        END;

        IF NOT EXISTS (
            SELECT 1
            FROM sys.columns AS c
            INNER JOIN sys.types AS t ON t.user_type_id = c.user_type_id
            WHERE c.object_id = OBJECT_ID(N'dbo.ServiceRequests')
              AND c.name = N'IsPhysicalDamage'
              AND t.name = N'bit'
              AND c.is_nullable = 0
        )
        BEGIN
            THROW 51103, 'IsPhysicalDamage exists but its type/nullability differs from the expected schema. Inspect the database.', 1;
        END;

        PRINT 'Already applied: AddPhysicalDamageToServiceRequests and its column are present.';
    END
    ELSE
    BEGIN
        IF @HasColumn = 1
        BEGIN
            THROW 51104, 'IsPhysicalDamage exists without its migration-history row. Inspect the database; no changes were made.', 1;
        END;

        SELECT TOP (1) @LatestMigrationId = MigrationId
        FROM dbo.__EFMigrationsHistory
        ORDER BY MigrationId DESC;

        IF ISNULL(@LatestMigrationId, N'') <> @ExpectedLatestMigrationId
        BEGIN
            THROW 51105, 'The latest migration is not AddServicePayments. Apply migrations in order and inspect the database.', 1;
        END;

        ALTER TABLE dbo.ServiceRequests
            ADD IsPhysicalDamage bit NOT NULL
                CONSTRAINT DF_ServiceRequests_IsPhysicalDamage DEFAULT (0);

        INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
        VALUES (@MigrationId, N'10.0.16');

        PRINT 'Applied: AddPhysicalDamageToServiceRequests.';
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
WHERE MigrationId = N'20261228170000_AddPhysicalDamageToServiceRequests';

SELECT
    c.name AS ColumnName,
    TYPE_NAME(c.user_type_id) AS DataType,
    c.is_nullable AS IsNullable
FROM sys.columns AS c
WHERE c.object_id = OBJECT_ID(N'dbo.ServiceRequests')
  AND c.name = N'IsPhysicalDamage';
