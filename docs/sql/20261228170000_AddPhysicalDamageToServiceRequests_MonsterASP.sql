/*
  DWS deployment migration
  Adds the physical-damage flag used by the warranty coverage workflow.
  Run this once against the deployed DWS database if you are not applying EF migrations.
*/
IF COL_LENGTH('dbo.ServiceRequests', 'IsPhysicalDamage') IS NULL
BEGIN
    ALTER TABLE dbo.ServiceRequests
    ADD IsPhysicalDamage bit NOT NULL
        CONSTRAINT DF_ServiceRequests_IsPhysicalDamage DEFAULT (0);
END;

IF OBJECT_ID('dbo.__EFMigrationsHistory', 'U') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1 FROM dbo.__EFMigrationsHistory
       WHERE MigrationId = '20261228170000_AddPhysicalDamageToServiceRequests'
   )
BEGIN
    INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES ('20261228170000_AddPhysicalDamageToServiceRequests', '10.0.16');
END;
