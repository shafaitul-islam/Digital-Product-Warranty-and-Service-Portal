# SSLCOMMERZ Sandbox on MonsterASP

This guide configures the existing SSLCOMMERZ V4 hosted-checkout integration in
`DWS/DWS.Web.UI` for the deployed Warranty & Product Service Portal.

Website: https://dws-warranty-portal.tryasp.net

The application is intentionally configured for **Sandbox only**. Do not use
Sandbox credentials to collect real customer payments.

## 1. Confirm the hosted database schema

The first MonsterASP database import for this site contained the original
16 tables. The payment feature also needs:

- `ServiceRequests.ServiceCharge`
- The `Payments` table and its foreign keys/indexes
- The `20261220160000_AddServicePayments` row in
  `__EFMigrationsHistory`

Before applying anything, open the database's **Run T-SQL** page and check:

```sql
SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
ORDER BY MigrationId;

SELECT OBJECT_ID(N'dbo.Payments', N'U') AS PaymentsTableObjectId;
SELECT COL_LENGTH(N'dbo.ServiceRequests', N'ServiceCharge') AS ServiceChargeColumnLength;
```

If the migration `20261220160000_AddServicePayments` is already recorded and
the `Payments` table/column exist, skip this section.

The hosted database's migration query showed this current baseline:

`20261111134538_InitialCreate` (EF Core ProductVersion `10.0.14`).

The repository includes a guarded, transactional SQL script at
`docs/sql/20261220160000_AddServicePayments_MonsterASP.sql`. It checks that
the observed hosted baseline remains the latest migration before making
changes. If the migration history differs, or the expected base tables/keys
are not present, the script stops without changing the schema.

To apply it:

1. Keep the original database export/backup. Do not delete it.
2. Download the corrected SQL file from this branch.
3. Open MonsterASP → **Databases** → the DWS database → **Import**.
4. Upload the corrected SQL file and import that file only.
5. Inspect the import detail log. On success, confirm the output shows
   migration `20261220160000_AddServicePayments`, a non-null
   `PaymentsTableObjectId`, and a `ServiceChargeColumnLength` of 9.
6. Confirm the `Payments` table is listed in MonsterASP.

The previous upload failed at the baseline check and reported zero rows
imported, so it did not apply the payment schema. Leave that failed log for
reference; do not re-run the old file.

**Migration-history note:** this hosted database records `InitialCreate`,
while the repository's current migration set contains `SeedCourses` as its
baseline. The current web startup does not automatically call
`Database.Migrate()`. Do not run EF migrations against this hosted database
until the local and hosted migration baselines have been reconciled.



## 2. Add the SSLCOMMERZ Sandbox environment variables

Do this on the **website** (not on the database):

**Websites → dws-warranty-portal.tryasp.net → Manage → Scripting → Environment variables**

Add these name/value pairs:

| Name | Value |
|---|---|
| `SslCommerz__StoreId` | Store ID from the active Sandbox store |
| `SslCommerz__StorePassword` | Store Password from the active Sandbox store |
| `SslCommerz__BaseUrl` | `https://sandbox.sslcommerz.com` |
| `SslCommerz__PublicBaseUrl` | `https://dws-warranty-portal.tryasp.net` |

The site already uses `ConnectionStrings__DefaultConnection` for SQL Server.
Keep that variable and do not replace it with the gateway settings.

.NET configuration maps the double underscore (`__`) to a nested section
separator, so these names populate the `SslCommerz` options section used by
`Program.cs`.

Never put Store ID/Password, the database password, or a full connection string
in `appsettings.json`, source code, screenshots, or GitHub. Keep them only in
MonsterASP Environment Variables (or local User Secrets for development).

After adding or editing the variables, click **Restart application (AppPool)**
from the Scripting page.

## 3. Publish the MVC application

The payment controller and gateway client are part of **DWS.Web.UI**. After
pulling this branch, publish that project with the existing MonsterASP Web
Deploy profile:

- Project: `DWS/DWS.Web.UI`
- Configuration: `Release`
- Target runtime: `Portable`
- Profile: `site121298-WebDeploy.pubxml` (your local profile name may vary)

The payment flow is implemented in `PaymentController`; the separate
`DWS.API` project is not the entry point for the hosted checkout.

The callback URLs are built from `SslCommerz:PublicBaseUrl` and sent when each
session is created:

- `/Payment/Success`
- `/Payment/Fail`
- `/Payment/Cancel`
- `/Payment/Ipn`

Use the exact public HTTPS domain above. Do not use localhost or an HTTP URL
for a hosted site.

## 4. How the payment flow works

1. Admin opens **Service Requests → Manage Request** and sets the service
   charge for an individual request.
2. A positive service charge must be between BDT 10.00 and BDT 500,000.00.
3. The customer opens **Service Requests** and selects **Pay Now**.
4. DWS creates a pending payment attempt and redirects the customer to the
   SSLCOMMERZ Sandbox hosted checkout.
5. SSLCOMMERZ calls the success/fail/cancel callback and may send an IPN.
6. DWS calls the server-side transaction validation API and checks the
   transaction ID, validation ID, amount, currency, payment status, and
   request/customer relationship before marking the payment successful.
7. Admin can assign/progress a chargeable request only after a successful
   validated payment.

The amount is reloaded from SQL Server; a value submitted by the browser is
never trusted. Card details are entered on the hosted SSLCOMMERZ page and are
not stored by DWS.

## 5. Sandbox test checklist

- [ ] HTTPS opens successfully at
      `https://dws-warranty-portal.tryasp.net`.
- [ ] The hosted database has the `Payments` table and
      `ServiceRequests.ServiceCharge` column.
- [ ] The four `SslCommerz__...` environment variables are present.
- [ ] The website AppPool has been restarted.
- [ ] The latest `DWS.Web.UI` build has been published.
- [ ] Admin sets a test service charge (at least BDT 10.00) on a request.
- [ ] The owning customer starts the payment and reaches the Sandbox checkout.
- [ ] Use only the current test payment information in the official
      SSLCOMMERZ Sandbox documentation.
- [ ] After the return/IPN, verify the payment row is `Success` only after
      server-side validation.
- [ ] Confirm the customer sees `Paid` and Admin can assign the request.

Official resources:

- Sandbox merchant portal: https://developer.sslcommerz.com/
- V4 integration documentation: https://developer.sslcommerz.com/doc/v4/

## 6. Troubleshooting

| Symptom | Check |
|---|---|
| `Invalid object name 'Payments'` | Apply the EF migration in section 1. |
| `Invalid column name 'ServiceCharge'` | Apply the EF migration in section 1. |
| Sandbox credentials are not configured | Add `SslCommerz__StoreId` and `SslCommerz__StorePassword`. |
| PublicBaseUrl error | Set `SslCommerz__PublicBaseUrl` to the exact public HTTPS URL. |
| Session initiation fails | Confirm the Sandbox store is Active and the Store ID/Password pair matches. |
| Callback returns to the wrong address | Confirm `SslCommerz__PublicBaseUrl` has no localhost/HTTP URL and restart the AppPool. |

