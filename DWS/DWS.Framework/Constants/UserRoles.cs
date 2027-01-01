// Purpose: Stores the role names used to control access to each part of the app.

namespace DWS.Framework.Constants;

// Stores the role names used throughout the application.
public static class UserRoles
{
    // Role for users who manage the entire application.
    public const string Admin = "Admin";

    // Role for customers who register products and request services.
    public const string Customer = "Customer";

    // Role for staff members who handle assigned service requests.
    public const string ServiceStaff = "Service Staff";
}
