# Digital Product Warranty and Service Portal

A role-based warranty and product service system built with ASP.NET Core MVC, ASP.NET Core Web API, Entity Framework Core and SQL Server.

## What the system does

- Customers create accounts, register products and follow warranty and service records.
- Service staff request access, wait for administrator approval and update only the service requests assigned to them.
- Administrators manage products, brands, categories, registrations, warranties, service requests, users, reports and notifications.
- A warranty QR code opens a public verification page. The API offers the same verification result as JSON.

## Solution structure

| Project | Responsibility |
|---|---|
| `DWS/DWS.Web.UI` | MVC website, Identity login and role-based portals |
| `API/DWS.API` | JSON API for warranty verification |
| `Business/DWS.Facade` | Business rules shared by the website and API |
| `DWS/DWS.DataAccess` | EF Core context, repositories and SQL Server configuration |
| `DWS/DWS.Framework` | Shared constants and application rules |
| `Library/DWS.Entities` | Database entities and enums |
| `DWS/DWS.Tests` | Automated tests for business rules |

## Requirements

- .NET 10 SDK
- SQL Server 2022 or later, or a compatible SQL Server instance
- Visual Studio 2026 or a compatible .NET IDE

## Database setup

For a **new, empty development database**:

1. Create a database named `DigitalProductWarrantyPortalDb` in SQL Server Management Studio.
2. Execute the repository's current `DatabaseSetup.sql` script once.

The script creates the current DWS schema, including service payments, physical-damage classification, final service charges and the filtered unique index that allows only one pending payment per service request. It records all five checked-in EF Core migrations in `__EFMigrationsHistory`. The application creates the Admin, Customer and Service Staff roles at startup.

For an existing database that was originally created from an earlier DWS schema, back it up first and use EF Core migrations from the repository root:

```powershell
dotnet restore .\DWS\DWS.slnx
dotnet ef database update --project .\DWS\DWS.DataAccess --startup-project .\DWS\DWS.Web.UI
```

**Never run `DatabaseSetup.sql` against a database that already contains DWS tables.** Do not manually change migration-history rows to make a database appear current. If the database has an older or custom schema, compare its tables, columns and `__EFMigrationsHistory` with the checked-in migrations before updating it.

The Development configuration currently uses:

```text
Server=.\SQLEXPRESS
Database=DigitalProductWarrantyPortalDb
Trusted_Connection=True
TrustServerCertificate=True
```

To use a different SQL Server instance, edit the Development connection string in both:

- `DWS/DWS.Web.UI/appsettings.Development.json`
- `API/DWS.API/appsettings.Development.json`

Do not put production credentials in source control. Set the `ConnectionStrings__DefaultConnection` environment variable in the production environment.

## Run the website

From the repository root:

```powershell
dotnet restore .\DWS\DWS.slnx
dotnet run --project .\DWS\DWS.Web.UI\DWS.Web.UI.csproj --launch-profile https
```

The default local HTTPS address is `https://localhost:7128`.

## Run the API

Open a second terminal at the repository root:

```powershell
dotnet run --project .\API\DWS.API\DWS.API.csproj --launch-profile https
```

The default local API addresses are:

- HTTPS: `https://localhost:7121`
- HTTP: `http://localhost:5226`

The API OpenAPI document is available in Development at `/openapi/v1.json`.

## Warranty verification

1. Sign in as an administrator.
2. Approve a customer product registration.
3. Issue a warranty from Admin > Warranty Management.
4. Open Admin > Warranty Management and scan the QR code, or use the Open verification link.
5. The public verification page shows product, serial number, purchase date, warranty dates and status.

The API endpoint is:

```http
GET /api/warranties/verify/{token}
```

Use a real 32-character token from an issued warranty. A malformed or unknown token returns `404 Not Found`. The public response does not include customer names, email addresses or phone numbers.

The status is calculated in the Business/Facade layer and shared by the MVC page and API. Public lookup is limited to 30 requests per minute per client IP.

## Run automated tests

From the repository root:

```powershell
dotnet test .\DWS\DWS.slnx --configuration Release
```

The warranty verification tests use EF Core InMemory; they do not need a SQL Server connection.

## First administrator

Admin accounts cannot be created from public registration. Follow [DWS Admin Setup and Verification](DWS/ADMIN-SETUP-AND-TESTING.md) to provision the first administrator through User Secrets.

## Before deployment

- Set a production SQL Server connection string through a protected environment variable or secret store.
- Use a real HTTPS domain so warranty QR codes contain a public address. A QR code created on localhost only works on the same computer.
- Provision the initial administrator using an approved operational process.
- Run automated tests and the manual role, database and QR verification checklist.
- Configure HTTPS certificates, backups, logging and database access for the hosting environment.
- Review data retention and privacy requirements before exposing the service publicly.
