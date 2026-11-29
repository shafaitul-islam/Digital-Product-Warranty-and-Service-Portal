// Purpose: Shows the public home page and privacy page.
using DWS.Web.UI.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace DWS.Web.UI.Controllers
{
    // Defines the HomeController type.
    public class HomeController : Controller
    {
        // Gets or shows index.
        public IActionResult Index()
        {
            return View();
        }

        // Handles the privacy operation.
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        // Handles the error operation.
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
