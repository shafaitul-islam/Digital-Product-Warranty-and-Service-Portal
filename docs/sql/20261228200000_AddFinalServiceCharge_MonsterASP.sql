-- Run this script once on the existing MonsterASP database.
-- It adds the final-charge column while keeping existing positive charges as final charges.

IF COL_LENGTH('dbo.ServiceRequests', 'FinalServiceCharge') IS NULL
BEGIN
    ALTER TABLE dbo.ServiceRequests
    ADD FinalServiceCharge decimal(18,2) NULL;
END;

UPDATE dbo.ServiceRequests
SET FinalServiceCharge = ServiceCharge
WHERE FinalServiceCharge IS NULL
  AND ServiceCharge > 0;

IF OBJECT_ID('dbo.__EFMigrationsHistory', 'U') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1
       FROM dbo.__EFMigrationsHistory
       WHERE MigrationId = '20261228200000_AddFinalServiceCharge'
   )
BEGIN
    INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES ('20261228200000_AddFinalServiceCharge', '10.0.16');
END;
