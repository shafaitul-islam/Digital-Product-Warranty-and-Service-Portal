// Purpose: Shows the public home page and privacy page.
using DWS.Web.UI.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace DWS.Web.UI.Controllers
{
    // Defines the HomeController type.
    public class HomeController : Controller
    {
        // Shows the public landing page.
        public IActionResult Index()
        {
            return View();
        }

        // Shows the privacy information page.
        public IActionResult Privacy()
        {
            return View();
        }

        // Stops the browser from saving the error page.
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        // Shows the error page with a request ID for support.
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
