# DWS Warranty Verification API

The API checks warranty tokens against the same SQL Server database used by the DWS web application.

## Start the applications

Run these commands from the repository root in separate terminal windows:

\`\`\`powershell
dotnet run --project .\API\DWS.API\DWS.API.csproj
\`\`\`

The API launch profile uses:

- HTTP: http://localhost:5226
- HTTPS: https://localhost:7121

Start the MVC website separately:

\`\`\`powershell
dotnet run --project .\DWS\DWS.Web.UI\DWS.Web.UI.csproj
\`\`\`

The Admin Warranties page creates a QR code that opens the public MVC verification page. The API is a separate JSON endpoint for other clients.

## Verify a warranty

\`\`\`http
GET /api/warranties/verify/{token}
\`\`\`

Example using PowerShell:

\`\`\`powershell
$token = "PASTE_A_REAL_32_CHARACTER_WARRANTY_TOKEN"
Invoke-RestMethod "http://localhost:5226/api/warranties/verify/$token"
\`\`\`

Use a token shown on the Admin > Warranties page. The all-zero token in \`DWS.API.http\` is only a placeholder.

The response includes product name, brand, model, serial number, purchase date, warranty dates, duration, validity and the current status.

A token that is malformed or does not match a warranty returns \`404 Not Found\`.

## Public QR verification page

The QR code in Admin > Warranties opens:

\`\`\`text
/warranty/verify/{token}
\`\`\`

This page checks the same database record and displays a readable result. It does not show customer names, email addresses or phone numbers.

## Database configuration

\`API/DWS.API/appsettings.json\` uses the same local SQL Server connection string as the MVC project. Change it to match your local SQL Server instance when needed.

For deployment, provide the connection string through a protected environment variable or secret store instead of committing production credentials to source control.

## API document

When the API runs in Development, its OpenAPI document is available at:

\`\`\`text
/openapi/v1.json
\`\`\`
