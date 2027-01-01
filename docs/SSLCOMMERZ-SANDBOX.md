# SSLCOMMERZ Sandbox – Service Request Payments

> **Hosted on MonsterASP?** Follow [MonsterASP SSLCOMMERZ deployment](MONSTERASP-SSLCOMMERZ-DEPLOYMENT.md)
> for the hosted database migration, HTTPS callback URL, and environment variables.

This integration is for the DWS ASP.NET Core MVC application and uses SSLCOMMERZ hosted checkout in **sandbox mode only**.

## Payment rule

- The customer pays only for their own service request.
- Admin reviews the request and assigns an active Service Staff member. The request moves to **Assigned** before the technician starts work.
- Service Staff inspects the product and submits the estimated service charge from the staff portal. This is an estimate, not the final charge.
- A charge of BDT 0 means no payment is required (for an eligible active-warranty repair). A non-zero estimate must be at least BDT 10.00 and no more than BDT 500,000.00.
- For paid service, Service Staff cannot move the request to **In Progress** until the customer has made at least one verified full or partial payment against the estimate. Warranty-covered service can proceed without payment.
- After the repair is completed by Service Staff, Admin reviews the actual work and approves the final service charge. The final amount can be higher or lower than the estimate, but cannot be lower than the amount already paid.
- The customer can then pay any remaining balance in full or in part.
- A payment is marked successful only after the server calls the SSLCOMMERZ validation API and checks the transaction ID, amount, currency, customer/request relationship and validation status.
- Failed and cancelled attempts remain in payment history. Only one pending online/cash payment attempt is allowed for a service request at a time, including while a risk review is open.
- A risk_level = 1 transaction stays pending for Admin review; Admin must check the transaction in the SSLCOMMERZ merchant panel before approving or rejecting it. The IPN endpoint acknowledges a flagged transaction after saving the review state so the gateway does not need to repeat the same notification.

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

This applies all pending migrations in the local DWS database, including the service estimate, Payments table, physical-damage flag and final-charge column. Do not create another migration for these existing changes. For a brand-new empty database, use the current root DatabaseSetup.sql script instead.

If the dotnet ef command is unavailable, install the EF CLI tool:

    dotnet tool install --global dotnet-ef

The latest migration also adds a filtered unique index on `Payments.ServiceRequestId`
for rows with `Status = Pending`. This prevents simultaneous checkout/cash
submissions from creating two pending attempts for the same service request.
The migration stops if duplicate pending rows already exist; inspect and
reconcile those rows before applying it.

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

1. Sign in as Admin, open a Pending service request, assign an active Service Staff member and set the status to **Assigned**.
2. Sign in as that Service Staff member and open the assigned request.
3. Inspect the product and submit an estimated service charge. For an active-warranty repair that is not physical damage, no estimate/payment is required.
4. Sign in as the owning Customer and open **Service Requests**. For a paid service, use **Pay Partial / Full Online** and enter the billing address, city, post code and mobile number.
5. Complete the payment on the SSLCOMMERZ sandbox hosted page using the test payment information currently published in the official SSLCOMMERZ sandbox documentation.
6. Return to DWS and confirm the Payment row is Success only after server-side validation. A paid request should now allow Service Staff to move it to **In Progress**.
7. As Service Staff, add work notes and move the request from In Progress to **Completed**.
8. As Admin, open the completed request and approve the final service charge. The final amount cannot be lower than the amount already paid.
9. As Customer, pay any remaining balance in full or in part. Confirm cash payments from Admin only after cash has actually been received.
10. For any flagged risk_level = 1 transaction, verify the Admin risk-review controls and do not approve it without checking the transaction in the SSLCOMMERZ merchant panel.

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
