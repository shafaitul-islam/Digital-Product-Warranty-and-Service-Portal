// Purpose: Handles customer pages for products, registrations, warranties and service requests.

using DWS.Framework.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DWS.Web.UI.Controllers;

// Handles pages and actions available to customers.
[Authorize(Roles = UserRoles.Customer)]
// Defines the CustomerController type.
public class CustomerController : Controller
{
    // Displays the customer dashboard.
    [HttpGet]
    // Gets or shows index.
    public IActionResult Index()
    {
        return View();
    }

    // Displays the products registered by the logged-in customer.
    [HttpGet]
    // Handles the my products operation.
    public IActionResult MyProducts()
    {
        return View();
    }
}
