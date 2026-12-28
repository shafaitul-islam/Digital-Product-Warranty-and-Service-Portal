// Purpose: Sets up the web app, services, security and request pipeline.

using DWS.DataAccess.Context;
using DWS.DataAccess.DependencyInjection;
using DWS.Entities.Models;
using DWS.Facade.DependencyInjection;
using DWS.Web.UI.Seeders;
using DWS.Web.UI.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

// Creates the application builder.
var builder = WebApplication.CreateBuilder(args);

// Registers MVC services for Controllers and Views.
builder.Services.AddControllersWithViews();

// Reads the SQL Server connection string from appsettings.json.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not found.");

// Registers the database context, repositories, and Unit of Work.
builder.Services.AddDataAccessServices(connectionString);

// Registers application facade services such as email and brand operations.
builder.Services.AddFacadeServices();

// Registers the SSLCOMMERZ sandbox settings and typed HTTP gateway client.
builder.Services.Configure<SslCommerzOptions>(
    builder.Configuration.GetSection(SslCommerzOptions.SectionName));
builder.Services.AddHttpClient<SslCommerzGatewayClient>();

// Configures ASP.NET Core Identity with ApplicationUser and integer-based roles.
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<int>>(options =>
    {
        // Defines password security requirements.
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        // Ensures each user has a unique email address.
        options.User.RequireUniqueEmail = true;

        // Temporarily locks accounts after repeated failed password attempts.
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

        // Email confirmation is not required for the current application workflow.
        options.SignIn.RequireConfirmedEmail = false;
    })
    // Stores Identity users and roles in the application's SQL Server database.
    .AddEntityFrameworkStores<ApplicationDbContext>()
    // Registers the default token provider required for password reset tokens.
    .AddDefaultTokenProviders();

// Configures the authentication cookie while keeping Identity's default
// security-stamp validation event intact.
builder.Services.ConfigureApplicationCookie(options =>
{
    // Redirects unauthenticated users to the Login page.
    options.LoginPath = "/Account/Login";

    // Redirects unauthorized users to the Access Denied page.
    options.AccessDeniedPath = "/Account/AccessDenied";

    // Sets the authentication cookie expiration time to 60 minutes.
    options.ExpireTimeSpan = TimeSpan.FromMinutes(60);

    // Renews the cookie expiration when the user remains active.
    options.SlidingExpiration = true;
});

// Limits public warranty lookups to reduce repeated token guessing.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("warranty-verification", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// Builds the application.
var app = builder.Build();

// Creates the default application roles in the database.
await RoleSeeder.SeedRolesAsync(app.Services);

// Configures error handling and security headers for production.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Redirects HTTP requests to HTTPS.
app.UseHttpsRedirection();

// Enables routing.
app.UseRouting();

app.UseRateLimiter();

// Checks the user's authentication cookie. Identity's built-in cookie
// validation and security-stamp checks remain enabled.
app.UseAuthentication();

// Rejects disabled accounts and stale role claims before authorization runs.
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var userManager = context.RequestServices
            .GetRequiredService<UserManager<ApplicationUser>>();
        var principal = context.User;
        var user = await userManager.GetUserAsync(principal);

        var rejectAuthentication = user == null || !user.IsActive;

        if (!rejectAuthentication && user != null)
        {
            var currentRoles = await userManager.GetRolesAsync(user);
            var principalRoles = principal.FindAll(
                    System.Security.Claims.ClaimTypes.Role)
                .Select(claim => claim.Value)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(role => role, StringComparer.Ordinal)
                .ToArray();

            var databaseRoles = currentRoles
                .Distinct(StringComparer.Ordinal)
                .OrderBy(role => role, StringComparer.Ordinal)
                .ToArray();

            rejectAuthentication = !principalRoles.SequenceEqual(databaseRoles);
        }

        if (rejectAuthentication)
        {
            await context.SignOutAsync(
                Microsoft.AspNetCore.Identity.IdentityConstants.ApplicationScheme);
            context.User = new System.Security.Claims.ClaimsPrincipal(
                new System.Security.Claims.ClaimsIdentity());
        }
    }

    await next();
});

// Applies authorization rules after authentication.
app.UseAuthorization();

// Maps static assets such as CSS, JavaScript, and images.
app.MapStaticAssets();

// Configures the default MVC route.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Starts the application.
app.Run();
