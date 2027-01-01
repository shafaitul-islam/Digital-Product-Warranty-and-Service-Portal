# DWS Admin Setup and Verification

## Database setup

For a **new, empty development database**:

1. In SQL Server Management Studio, create `DigitalProductWarrantyPortalDb`.
2. Execute the repository's current `DatabaseSetup.sql` script once.
3. Confirm that `Payments`, `ServiceRequests` (including `IsPhysicalDamage`, `ServiceCharge` and `FinalServiceCharge`) and `__EFMigrationsHistory` exist before starting the web app.

The current script creates the latest schema and records all five checked-in migrations:
`20261124121719_SeedCourses`, `20261220160000_AddServicePayments`,
`20261228170000_AddPhysicalDamageToServiceRequests`,
`20261228200000_AddFinalServiceCharge` and
`20270101000000_EnforceSinglePendingPaymentPerRequest`.

For an existing local database, back it up first and apply pending migrations from the repository root:

```powershell
dotnet restore .\DWS\DWS.slnx
dotnet ef database update --project .\DWS\DWS.DataAccess --startup-project .\DWS\DWS.Web.UI
```

**Do not run `DatabaseSetup.sql` against an existing DWS database.** Some deployed databases were created from the earlier `20261111134538_InitialCreate` baseline, while the checked-in migration set uses `SeedCourses`. Compare the schema and `__EFMigrationsHistory` before applying EF migrations to such a database. Do not replace migration IDs or manually mark a migration as applied unless its complete schema is already present.

For local development, the website and API read the connection string from their respective `appsettings.Development.json` files. For deployment, use the `ConnectionStrings__DefaultConnection` environment variable or a protected secret store.

## Administrator access

The public customer registration flow never assigns the Admin role. Admin access is restricted by the `[Authorize(Roles = UserRoles.Admin)]` policy on `AdminController`.

If the database already contains a verified administrator account, confirm that the account is active and has the `Admin` role. Do not add the role through public registration.

For a new development database, the first administrator can be provisioned using ASP.NET Core User Secrets. Run these commands from the web project directory in PowerShell:

```powershell
cd DWS\DWS.Web.UI
dotnet user-secrets init
dotnet user-secrets set "AdminBootstrap:Email" "your-admin-email@example.com"
dotnet user-secrets set "AdminBootstrap:FullName" "DWS Administrator"
dotnet user-secrets set "AdminBootstrap:Password" "Use-A-Unique-Strong-Password-27"
dotnet run
```

Use a unique password with at least 8 characters, including uppercase and lowercase letters and a number. Do not commit secrets to Git, put them in appsettings.json, or paste them into issue/PR comments.

After the first successful startup and administrator creation, remove the bootstrap values:

```powershell
dotnet user-secrets remove "AdminBootstrap:Email"
dotnet user-secrets remove "AdminBootstrap:FullName"
dotnet user-secrets remove "AdminBootstrap:Password"
```

The administrator account and role remain in the database. In a deployed environment, provision the initial administrator through a controlled operational process and protected environment configuration; never expose a public Admin registration endpoint.

## Run the API

Open a second PowerShell terminal at the repository root:

```powershell
dotnet run --project .\API\DWS.API\DWS.API.csproj --launch-profile https
```

The API listens on `https://localhost:7121`. Use a real token from Admin > Warranty Management:

```powershell
$token = "PASTE_A_REAL_32_CHARACTER_TOKEN"
Invoke-RestMethod "https://localhost:7121/api/warranties/verify/$token"
```

The public verification page is `/warranty/verify/{token}`. The JSON API and MVC page use the same Facade service to calculate warranty status. Public lookup is rate-limited to 30 requests per minute per client IP.

## Automated tests

Run the test suite from the repository root:

```powershell
dotnet test .\DWS\DWS.slnx --configuration Release
```

The warranty verification tests use EF Core InMemory and do not need a SQL Server connection.

## Local verification checklist

Run these checks against the local development instance and record the actual result before merge:

1. Open `/Admin/Dashboard` in a private/incognito browser without signing in. It must redirect to `/Account/Login`.
2. Sign in as a Customer. Opening `/Admin/Dashboard` directly must lead to `/Account/AccessDenied`.
3. Sign in as an active Admin. The dashboard and all Admin navigation routes should open.
4. Deactivate a test account from Users. Its current authenticated session must be rejected on its next request.
5. Remove the Admin role from a test administrator. The old role cookie must no longer authorize Admin requests.
6. Create, edit and delete a test Product. A Product with registrations must not be deletable.
7. Create, edit and deactivate a Brand and Category.
8. Create and activate a Service Staff account. As Admin, assign it to a Pending request and set the status to Assigned. As Service Staff, inspect the product and submit an estimate. For paid service, verify the customer can pay in full or in part and that the request cannot move to In Progress until a successful payment is recorded. Complete the request as Service Staff, then approve the final charge as Admin. Verify the status/estimate/approval history and customer notifications.
9. Approve and reject pending Product Registrations. Verify the reviewer/date/remarks and notification rows.
10. Issue a Warranty only for an approved registration. Verify duplicate issuance is prevented, the end date is calculated, and activation changes work.
11. Open Admin > Warranty Management. Scan a QR code and confirm the correct product and warranty details are displayed.
12. Call the API with a real token and an invalid token. The real token must return HTTP 200; an invalid token must return HTTP 404.
13. Search users and products, edit the signed-in profile, change the password, open Notifications, view Reports/Settings, and download the CSV report.
14. Verify every POST action rejects a request without a valid anti-forgery token.
15. Verify that public warranty verification returns HTTP 429 when the rate limit is exceeded.
16. Simulate a gateway payment with `risk_level = 1`. Confirm the payment stays Pending, the Customer sees an administrator-review message, and Admin can approve or reject it only after reviewing the provider transaction reference.
17. Confirm Admin cannot change an assigned technician after work has started, change physical-damage classification after an estimate/payment, deactivate staff with open requests, or reject/cancel a request while a payment is pending/successful.
18. Start two online/cash payment submissions for the same service request at nearly the same time. Confirm the filtered unique index allows only one Pending payment row and the other submission gets a friendly message.

## Release gate

Do not merge this branch or deploy to a production server until the local database/browser checks above pass, the latest CI run passes for the current branch head, and Admin authorization has been independently verified. The Admin UI is not production-approved merely because its pages render.
