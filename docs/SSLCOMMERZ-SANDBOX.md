# SSLCOMMERZ Sandbox – Service Request Payments

> **Hosted on MonsterASP?** Follow [MonsterASP SSLCOMMERZ deployment](MONSTERASP-SSLCOMMERZ-DEPLOYMENT.md)
> for the hosted database migration, HTTPS callback URL, and environment variables.

This integration is for the DWS ASP.NET Core MVC application and uses SSLCOMMERZ hosted checkout in **sandbox mode only**.

## Payment rule

- The customer pays only for an individual service request.
- Admin sets that request's service charge in **Admin > Service Requests > Manage Request**.
- A charge of BDT 0 means no payment is required. A non-zero charge must be at least BDT 10.00 and no more than BDT 500,000.00, matching the documented SSLCOMMERZ transaction range.
- A request with a positive charge cannot be assigned to a technician or moved to In Progress/Completed until a successful payment has been validated.
- A customer can pay only for their own service request.
- A payment is marked successful only after the server calls the SSLCOMMERZ validation API and checks the transaction ID, amount, currency and validation status.
- Failed and cancelled attempts remain in payment history. A customer may start another attempt after the previous attempt is no longer pending.

## 1. Configure sandbox credentials

Create/get sandbox credentials from the SSLCOMMERZ developer portal:
https://developer.sslcommerz.com/

Do not commit Store ID or Store Password to GitHub.

From the repository root, set ASP.NET Core User Secrets:

    dotnet user-secrets set "SslCommerz:StoreId" "YOUR_SANDBOX_STORE_ID" --project DWS/DWS.Web.UI
    dotnet user-secrets set "SslCommerz:StorePassword" "YOUR_SANDBOX_STORE_PASSWORD" --project DWS/DWS.Web.UI

The application already has a UserSecretsId in its project file.

## 2. Apply the database migration

From the repository root:

The service-payment migration is included in this branch. Apply it with:

    dotnet ef database update --project DWS/DWS.DataAccess --startup-project DWS/DWS.Web.UI

This adds the ServiceCharge column to ServiceRequests and creates the Payments table. Do not create another migration for the same changes.

If the dotnet ef command is unavailable, install the EF CLI tool:

    dotnet tool install --global dotnet-ef

## 3. Expose localhost using ngrok

SSLCOMMERZ must be able to reach the success, fail, cancel and IPN endpoints. A normal localhost URL is not publicly reachable.

Install the ngrok CLI, add your ngrok authtoken, and run the DWS Web UI locally. Note its HTTPS port. For an app listening on port 7128:

    ngrok config add-authtoken YOUR_NGROK_AUTHTOKEN
    ngrok http https://localhost:7128

Use the HTTPS forwarding URL printed by ngrok. Free accounts use an assigned development domain; confirm the exact domain in the ngrok dashboard.

Important: open the DWS website in your browser using this ngrok HTTPS address (not localhost), and sign in there before starting the payment. This ensures the customer login cookie belongs to the same public host that receives the gateway callback.

Set that public URL in User Secrets:

    dotnet user-secrets set "SslCommerz:PublicBaseUrl" "https://YOUR-NGROK-HOST.ngrok-free.app" --project DWS/DWS.Web.UI

Restart the Web UI after changing secrets.

In the SSLCOMMERZ sandbox merchant panel, configure the IPN listener URL as:

    https://YOUR-NGROK-HOST.ngrok-free.app/Payment/Ipn

The callback URLs are also sent with every payment-session request.

## 4. Test the complete flow

1. Sign in as Admin.
2. Open a service request and select **Manage Request**.
3. Enter a service charge greater than zero. Keep the request status as Pending and save.
4. Sign in as the Customer who owns that request.
5. Open **Service Requests** and select **Pay Now** for that specific request.
6. Enter billing address, city, post code and mobile number.
7. Complete the payment on the SSLCOMMERZ sandbox hosted page using the test payment information currently published in the official SSLCOMMERZ sandbox documentation.
8. Return to DWS. The Payment row should be Success only after server-side validation succeeds.
9. Admin can now assign the request to an active Service Staff member.

Official documentation:
- https://developer.sslcommerz.com/doc/v4/
- https://developer.sslcommerz.com/index.html

## Security notes

- This application only accepts the sandbox API host (sandbox.sslcommerz.com).
- Store credentials are read from User Secrets or environment variables.
- The amount and service-request owner are reloaded from SQL Server; browser-supplied amounts are never trusted.
- Payment callbacks do not directly mark a payment as successful. The server validates it with SSLCOMMERZ first.
- Card number, CVV and OTP are entered only on the hosted SSLCOMMERZ page and are not stored by DWS.
- Use an HTTPS public tunnel for local testing. Do not use the sandbox integration for collecting real customer funds.
