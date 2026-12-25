// Purpose: Handles public registration, role-based sign-in and sign-out.

using DWS.Entities.Models;
using DWS.Framework.Constants;
using DWS.Web.UI.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DWS.Web.UI.Controllers;

// Handles account creation, authentication and access messages.
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // Displays the registration form.
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    // Creates a customer or service staff account.
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var isServiceStaff = model.AccountType == "ServiceStaff";
        var selectedRole = isServiceStaff
            ? UserRoles.ServiceStaff
            : UserRoles.Customer;

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber?.Trim(),
            // Service staff must be activated by an administrator before sign-in.
            IsActive = !isServiceStaff,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // Assigns only the role selected in the registration form.
        var roleResult = await _userManager.AddToRoleAsync(user, selectedRole);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        if (isServiceStaff)
        {
            // The admin activates staff accounts from Admin > User Management.
            TempData["RegistrationMessage"] =
                "Your Service Man account request has been created. An administrator must approve and activate it before you can sign in.";

            return RedirectToAction(nameof(Login));
        }

        // Customers can use the portal as soon as registration is complete.
        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Customer");
    }

    // Displays the shared sign-in page for all account roles.
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // Signs in the user and sends them to the correct role workspace.
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginViewModel model,
        string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var account = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (account == null)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        if (!account.IsActive)
        {
            // Verify the password before explaining that a staff account is pending.
            var inactivePasswordResult = await _signInManager.CheckPasswordSignInAsync(
                account,
                model.Password,
                lockoutOnFailure: true);

            if (inactivePasswordResult.Succeeded &&
                await _userManager.IsInRoleAsync(account, UserRoles.ServiceStaff))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your Service Man account is waiting for administrator approval. You can sign in after it is activated.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
            }

            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            account,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        // Return URLs are accepted only inside the user's own role area.
        if (await _userManager.IsInRoleAsync(account, UserRoles.Admin))
        {
            if (IsRoleReturnUrl(returnUrl, "/Admin"))
            {
                return LocalRedirect(returnUrl!);
            }

            return RedirectToAction("Dashboard", "Admin");
        }

        if (await _userManager.IsInRoleAsync(account, UserRoles.Customer))
        {
            if (IsRoleReturnUrl(returnUrl, "/Customer"))
            {
                return LocalRedirect(returnUrl!);
            }

            return RedirectToAction("Index", "Customer");
        }

        if (await _userManager.IsInRoleAsync(account, UserRoles.ServiceStaff))
        {
            if (IsRoleReturnUrl(returnUrl, "/ServiceStaff"))
            {
                return LocalRedirect(returnUrl!);
            }

            return RedirectToAction("Dashboard", "ServiceStaff");
        }

        // Users without an application role are not allowed into a workspace.
        await _signInManager.SignOutAsync();
        ModelState.AddModelError(
            string.Empty,
            "Your account does not have an application role. Contact the administrator.");

        return View(model);
    }

    // Checks that a return URL belongs to the user's own portal.
    private bool IsRoleReturnUrl(string? returnUrl, string rolePath)
    {
        if (string.IsNullOrWhiteSpace(returnUrl) || !Url.IsLocalUrl(returnUrl))
        {
            return false;
        }

        return returnUrl.Equals(rolePath, StringComparison.OrdinalIgnoreCase)
            || returnUrl.StartsWith(rolePath + "/", StringComparison.OrdinalIgnoreCase)
            || returnUrl.StartsWith(rolePath + "?", StringComparison.OrdinalIgnoreCase);
    }

    // Ends the current user session.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // Displays the access-denied page.
    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
