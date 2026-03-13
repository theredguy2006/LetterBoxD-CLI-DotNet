using Microsoft.AspNetCore.Mvc;
using LetterboxdClone.Models;
using LetterboxdClone.Data;
using LetterboxdClone.Middleware;
using System.Text.Json;

namespace LetterboxdClone.Controllers
{
    public class AuthController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        // Test OTP values matching Django
        private const string OTP_TEST_VALUE = "1234";
        private const string EMAIL_VERIFY_OTP = "654321";
        private const int OTP_MAX_TRIES = 3;

        public AuthController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: /login/ and /
        [HttpGet]
        [Route("")]
        [Route("login")]
        public IActionResult Login()
        {
            // If already logged in, redirect to home
            if (!string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail")))
            {
                return RedirectToAction("Homepage", "Home");
            }

            ViewBag.SignupSuccess = TempData["SignupSuccess"] ?? false;
            return View();
        }

        // POST: /login/
        [HttpPost]
        [Route("login")]
        public IActionResult Login(string email, string password, bool keepSignedIn = false)
        {
            Console.WriteLine($"Login attempt - Email: {email}, Password length: {password?.Length ?? 0}");

            var errors = new Dictionary<string, string>();
            var form = new { email, keepSignedIn };

            // Validation
            if (string.IsNullOrWhiteSpace(email))
            {
                errors["email"] = "Email is required.";
            }
            else if (!email.Contains("@") || !email.Contains("."))
            {
                errors["email"] = "Email is invalid.";
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                errors["password"] = "Password is required.";
            }

            if (errors.Any())
            {
                ViewBag.Errors = errors;
                ViewBag.Form = form;
                return View();
            }

            // Find user
            var user = _context.Users.FirstOrDefault(u => u.Email == email);
            if (user == null)
            {
                Console.WriteLine($"No user found with email: {email}");
                errors["general"] = "Incorrect email or password.";
                ViewBag.Errors = errors;
                ViewBag.Form = form;
                return View();
            }

            Console.WriteLine($"User found: {user.Email}, checking password...");

            // Check password using BCrypt
            if (user.CheckPassword(password))
            {
                Console.WriteLine($"Password check successful for {user.Email}");

                // Set session
                UserHelper.SetCurrentUser(HttpContext, user, keepSignedIn);

                return RedirectToAction("Homepage", "Home");
            }
            else
            {
                Console.WriteLine($"Password check failed for {user.Email}");
                errors["general"] = "Incorrect email or password.";
                ViewBag.Errors = errors;
                ViewBag.Form = form;
                return View();
            }
        }

        // GET: /signup/
        [HttpGet]
        [Route("signup")]
        public IActionResult Signup()
        {
            // If already logged in, redirect to home
            if (!string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail")))
            {
                return RedirectToAction("Homepage", "Home");
            }
            return View();
        }

        // POST: /signup/
        [HttpPost]
        [Route("signup")]
        public IActionResult Signup(string email, string username, string password, string confirm_password)
        {
            var errors = new Dictionary<string, string>();
            var form = new { email, username };

            // Validation
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                errors["general"] = "All fields are required.";
            }
            else
            {
                if (!email.Contains("@") || !email.Contains("."))
                {
                    errors["email"] = "Please enter a valid email address.";
                }

                if (_context.Users.Any(u => u.Username == username))
                {
                    errors["username"] = "Username already exists.";
                }

                if (_context.Users.Any(u => u.Email == email))
                {
                    errors["email"] = "Email already registered.";
                }

                if (password.Length < 6)
                {
                    errors["password"] = "Password must be at least 6 characters.";
                }

                if (password != confirm_password)
                {
                    errors["confirm_password"] = "Passwords do not match.";
                }
            }

            if (errors.Any())
            {
                ViewBag.Errors = errors;
                ViewBag.Form = form;
                return View();
            }

            // Create user
            var user = new UsersData
            {
                Username = username,
                Email = email,
                Pfp = "assets/pfp/default.jpeg"
            };
            user.SetPassword(password);

            _context.Users.Add(user);
            _context.SaveChanges();

            // Set success message for login page
            TempData["SignupSuccess"] = true;

            return RedirectToAction("Login");
        }

        // POST: /logout/
        [HttpPost]
        [Route("logout")]
        public IActionResult Logout()
        {
            UserHelper.ClearCurrentUser(HttpContext);
            return RedirectToAction("Login");
        }

        // GET: /forgot-password/
        [HttpGet]
        [Route("forgot-password")]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // POST: /forgot-password/ (AJAX endpoint)
        [HttpPost]
        [Route("forgot-password")]
        public IActionResult ForgotPassword([FromForm] string email, [FromForm] string? otp, [FromForm] string step)
        {
            if (step == "email")
            {
                var user = _context.Users.FirstOrDefault(u => u.Email == email);
                if (user == null)
                {
                    return Json(new { success = false, error = "Email not found." });
                }

                HttpContext.Session.SetInt32("OTPTries", 0);
                HttpContext.Session.SetString("ResetEmail", email);

                return Json(new { success = true, message = "OTP sent (testing: 1234)" });
            }
            else if (step == "otp")
            {
                var tries = HttpContext.Session.GetInt32("OTPTries") ?? 0;

                if (tries >= OTP_MAX_TRIES)
                {
                    return Json(new { success = false, error = "Maximum OTP attempts exceeded." });
                }

                if (otp == OTP_TEST_VALUE)
                {
                    HttpContext.Session.SetInt32("OTPTries", 0);
                    return Json(new { success = true, message = "OTP verified." });
                }
                else
                {
                    tries++;
                    HttpContext.Session.SetInt32("OTPTries", tries);
                    var remaining = OTP_MAX_TRIES - tries;
                    return Json(new { success = false, error = $"Incorrect OTP. {remaining} tries left." });
                }
            }

            return Json(new { success = false, error = "Invalid request." });
        }

        // GET: /reset-password/
        [HttpGet]
        [Route("reset-password")]
        public IActionResult ResetPassword()
        {
            var resetEmail = HttpContext.Session.GetString("ResetEmail");
            if (string.IsNullOrEmpty(resetEmail))
            {
                return RedirectToAction("ForgotPassword");
            }
            return View();
        }

        // POST: /reset-password/
        [HttpPost]
        [Route("reset-password")]
        public IActionResult ResetPassword(string password, string confirmPassword)
        {
            var resetEmail = HttpContext.Session.GetString("ResetEmail");
            if (string.IsNullOrEmpty(resetEmail))
            {
                return Json(new { success = false, error = "Session expired. Please try again." });
            }

            if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                return Json(new { success = false, error = "All fields required." });
            }

            if (password != confirmPassword)
            {
                return Json(new { success = false, error = "Passwords do not match." });
            }

            if (password.Length < 6)
            {
                return Json(new { success = false, error = "Password must be at least 6 characters." });
            }

            var user = _context.Users.FirstOrDefault(u => u.Email == resetEmail);
            if (user == null)
            {
                return Json(new { success = false, error = "User not found." });
            }

            user.SetPassword(password);
            _context.SaveChanges();

            HttpContext.Session.Remove("ResetEmail");

            return Json(new { success = true, message = "Password updated successfully." });
        }

        // GET: /verify-email/
        [HttpGet]
        [Route("verify-email")]
        public IActionResult VerifyEmail()
        {
            return View();
        }

        // POST: /verify-email/
        [HttpPost]
        [Route("verify-email")]
        public IActionResult VerifyEmail(string email, string otp)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(otp))
            {
                return Json(new { success = false, error = "All fields required." });
            }

            if (otp == EMAIL_VERIFY_OTP)
            {
                return Json(new { success = true, message = "Email verified successfully." });
            }
            else
            {
                return Json(new { success = false, error = "Incorrect OTP." });
            }
        }
    }
}