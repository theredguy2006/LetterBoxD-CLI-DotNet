using LetterboxdClone.Middleware;
using LetterboxdClone.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace LetterboxdClone.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            // Redirect to login if not authenticated
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail")))
            {
                return RedirectToAction("Login", "Auth");
            }
            return RedirectToAction("Homepage");
        }

        // GET: /home/
        [Route("home")]
        public IActionResult Homepage()
        {
            // Check authentication
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail")))
            {
                return RedirectToAction("Login", "Auth");
            }
            return View("Homepage"); // Make sure this matches the view name
        }

        // GET: /your-movies/
        [Route("your-movies")]
        [CustomLoginRequired]
        public IActionResult YourMovies()
        {
            return View("YourMovies"); // This will look for Views/Home/YourMovies.cshtml
        }

        // GET: /watchlist/
        [Route("watchlist")]
        [CustomLoginRequired]
        public IActionResult Watchlist()
        {
            return View("Watchlist"); // This will look for Views/Home/Watchlist.cshtml
        }

        // GET: /contact/
        [Route("contact")]
        [CustomLoginRequired]
        public IActionResult Contact()
        {
            return View("Contact"); // This will look for Views/Home/Contact.cshtml
        }

        // GET: /account/
        [Route("account")]
        [CustomLoginRequired]
        public IActionResult AccountInfo()
        {
            return View("AccountInfo"); // This will look for Views/Home/AccountInfo.cshtml
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}