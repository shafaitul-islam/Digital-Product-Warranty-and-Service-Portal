# SSLCOMMERZ Sandbox on MonsterASP

This guide configures the existing SSLCOMMERZ V4 hosted-checkout integration in
`DWS/DWS.Web.UI` for the deployed Warranty & Product Service Portal.

Website: https://dws-warranty-portal.tryasp.net

The application is intentionally configured for **Sandbox only**. Do not use
Sandbox credentials to collect real customer payments.

## 1. Confirm the hosted database schema

The hosted database was originally imported from an older DWS baseline. Keep the
database backup/export and inspect the exact migration history before applying
any schema changes.

Run this query from MonsterASP **Run T-SQL**:

```sql
SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
ORDER BY MigrationId;

SELECT
    OBJECT_ID(N'dbo.Payments', N'U') AS PaymentsTableObjectId,
    COL_LENGTH(N'dbo.ServiceRequests', N'ServiceCharge') AS ServiceChargeLength,
    COL_LENGTH(N'dbo.ServiceRequests', N'IsPhysicalDamage') AS IsPhysicalDamageLength,
    COL_LENGTH(N'dbo.ServiceRequests', N'FinalServiceCharge') AS FinalServiceChargeLength,
    CASE WHEN EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.Payments')
          AND name = N'IX_Payments_ServiceRequestId_Pending'
          AND is_unique = 1 AND has_filter = 1
    ) THEN 1 ELSE 0 END AS SinglePendingPaymentIndexPresent;
```

The current application expects all of the following:

- `dbo.Payments` table, with its customer/request foreign keys and indexes.
- `ServiceRequests.ServiceCharge decimal(18,2) NOT NULL`.
- `ServiceRequests.IsPhysicalDamage bit NOT NULL`.
- `ServiceRequests.FinalServiceCharge decimal(18,2) NULL`.
- Unique filtered index `IX_Payments_ServiceRequestId_Pending`, which enforces at most one Pending payment attempt per request.

The observed legacy hosted baseline was
`20261111134538_InitialCreate` (EF Core ProductVersion `10.0.14`). The
repository's checked-in migrations use `20261124121719_SeedCourses` as their
baseline. Because those migration IDs differ, **do not run
`dotnet ef database update` against this legacy hosted database until the
baseline and existing schema have been reconciled**.

For the known legacy baseline, the guarded SQL scripts in
`docs/sql/` can bring the hosted schema forward. Run only missing migrations,
in this exact order, and inspect each script's verification output before
continuing:

1. `20261220160000_AddServicePayments_MonsterASP.sql` — expects the latest
   migration to be `20261111134538_InitialCreate`; adds
   `ServiceCharge` and the `Payments` table.
2. `20261228170000_AddPhysicalDamageToServiceRequests_MonsterASP.sql` —
   expects `20261220160000_AddServicePayments`; adds
   `IsPhysicalDamage`.
3. `20261228200000_AddFinalServiceCharge_MonsterASP.sql` — expects
   `20261228170000_AddPhysicalDamageToServiceRequests`; adds
   `FinalServiceCharge` and copies existing positive service charges into
   it so older requests keep their current payable amount.
4. `20270101000000_EnforceSinglePendingPaymentPerRequest_MonsterASP.sql` —
   expects `20261228200000_AddFinalServiceCharge`; adds the unique filtered
   index that prevents concurrent online/cash payment attempts from creating
   more than one Pending payment for a request. It stops if duplicate Pending
   rows already exist; review them manually rather than deleting payment history.

Each script checks the expected migration order and schema state and uses a
transaction. If a script reports a different migration baseline, a missing
history/schema object, duplicate Pending payments or a mismatched column type,
stop and inspect the database. Do not force an update by inserting
migration-history rows manually. If the hosted database already has a later
migration, skip the earlier script only after confirming that its schema and
history row are both present.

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

1. Admin reviews the Pending request and assigns an active Service Staff
   member. The request moves to **Assigned**.
2. Service Staff inspects the product and submits an estimated service charge
   from the staff portal. An active-warranty repair that is not physical damage
   does not need a charge.
3. For paid service, the customer opens **Service Requests** and pays the
   estimate in full or in part using SSLCOMMERZ or cash.
4. A positive estimate must be between BDT 10.00 and BDT 500,000.00. Service
   Staff cannot move the request to **In Progress** until at least one full or
   partial payment is verified. Warranty-covered service can proceed without
   payment.
5. SSLCOMMERZ calls the success/fail/cancel callback and may send an IPN. DWS
   calls the server-side validation API and checks the transaction ID,
   validation ID, amount, currency, payment status, and request/customer
   relationship before marking the payment successful.
6. Service Staff records the repair notes and moves the request from
   **In Progress** to **Completed**.
7. Admin reviews the actual repair and approves the final service charge. The
   final amount can increase or decrease from the estimate, but cannot be
   lower than the amount already paid.
8. The customer pays any remaining balance. Cash payments are confirmed by
   Admin only after the cash has actually been received.
9. If SSLCOMMERZ returns `risk_level = 1`, the payment stays Pending. Admin
   must check the transaction in the SSLCOMMERZ merchant panel before using
   the risk-review approval or rejection controls in the request details page.

The amount is reloaded from SQL Server; a value submitted by the browser is
never trusted. Card details are entered on the hosted SSLCOMMERZ page and are
not stored by DWS.

## 5. Sandbox test checklist

- [ ] HTTPS opens successfully at
      `https://dws-warranty-portal.tryasp.net`.
- [ ] The hosted database has the `Payments` table, all three
      service-charge columns (`ServiceCharge`, `IsPhysicalDamage`,
      `FinalServiceCharge`) and the unique pending-payment index.
- [ ] The four `SslCommerz__...` environment variables are present.
- [ ] The website AppPool has been restarted.
- [ ] The latest `DWS.Web.UI` build has been published.
- [ ] Admin assigns a Pending request to an active Service Staff member.
- [ ] Service Staff submits a test estimate (at least BDT 10.00) for paid service.
- [ ] The owning customer pays a full or partial amount and reaches the Sandbox checkout.
- [ ] Use only the current test payment information in the official
      SSLCOMMERZ Sandbox documentation.
- [ ] After the return/IPN, verify the payment row is `Success` only after
      server-side validation.
- [ ] Confirm paid requests cannot move to In Progress until a successful payment exists.
- [ ] Service Staff completes the request; Admin approves the final charge; customer pays any remaining balance.
- [ ] Verify a `risk_level = 1` payment remains Pending until Admin reviews and approves/rejects it.
- [ ] Start two payment attempts for the same request at nearly the same time. Confirm only one Pending row can be created.
- [ ] Confirm an IPN status of `VALIDATED` is processed like `VALID`, and a risk-reviewed IPN is acknowledged without being marked Success.

Official resources:

- Sandbox merchant portal: https://developer.sslcommerz.com/
- V4 integration documentation: https://developer.sslcommerz.com/doc/v4/

## 6. Troubleshooting

| Symptom | Check |
|---|---|
| `Invalid object name 'Payments'` | Apply the EF migration in section 1. |
| `Invalid column name 'ServiceCharge'`, `IsPhysicalDamage` or `FinalServiceCharge` | Inspect the migration history and apply the next guarded SQL migration in section 1. |
| Pending payment unique-index migration reports duplicate rows | Review each request with multiple Pending payments, reconcile with SSLCOMMERZ/cash records, close only confirmed terminal attempts, and rerun the script. Do not delete payment history. |
| Only one payment can be started for a service request | Continue or resolve the existing Pending attempt first. The database enforces this rule to avoid duplicate checkout sessions. |
| Sandbox credentials are not configured | Add `SslCommerz__StoreId` and `SslCommerz__StorePassword`. |
| PublicBaseUrl error | Set `SslCommerz__PublicBaseUrl` to the exact public HTTPS URL. |
| Session initiation fails | Confirm the Sandbox store is Active and the Store ID/Password pair matches. |
| Callback returns to the wrong address | Confirm `SslCommerz__PublicBaseUrl` has no localhost/HTTP URL and restart the AppPool. |

