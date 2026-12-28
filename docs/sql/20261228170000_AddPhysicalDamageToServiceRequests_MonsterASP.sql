/*
  DWS deployment migration
  Adds the physical-damage flag used by the warranty coverage workflow.
  Run this once against the deployed DWS database before deploying the new app.
*/
IF COL_LENGTH('dbo.ServiceRequests', 'IsPhysicalDamage') IS NULL
BEGIN
    ALTER TABLE dbo.ServiceRequests
    ADD IsPhysicalDamage bit NOT NULL
        CONSTRAINT DF_ServiceRequests_IsPhysicalDamage DEFAULT (0);
END;
