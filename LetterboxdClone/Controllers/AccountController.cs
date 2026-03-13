using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LetterboxdClone.Models;
using LetterboxdClone.Data;
using LetterboxdClone.Middleware;
using System.Text.Json;

namespace LetterboxdClone.Controllers
{
    [Route("api")]
    [CustomLoginRequired]
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public AccountController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [Route("account")]
        [HttpGet]
        public IActionResult AccountInfoPage()
        {
            return View("~/Views/Home/AccountInfo.cshtml");
        }

        [HttpGet("account-info")]
        public async Task<IActionResult> GetAccountInfo()
        {
            var user = UserHelper.GetCurrentUser(HttpContext, _context);
            if (user == null)
            {
                return Unauthorized(new { success = false, error = "Authentication required." });
            }

            return Json(new
            {
                success = true,
                user_id = user.Id,
                username = user.Username,
                email = user.Email,
                pfp = user.Pfp
            });
        }

        [HttpPost("account-info")]
        public async Task<IActionResult> UpdateAccountInfo()
        {
            var user = UserHelper.GetCurrentUser(HttpContext, _context);
            if (user == null)
            {
                return Unauthorized(new { success = false, error = "Authentication required." });
            }

            try
            {
                string requestBody = await new StreamReader(Request.Body).ReadToEndAsync();
                var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(requestBody);

                if (data == null)
                {
                    return Json(new { success = false, error = "Invalid request data." });
                }

                string newUsername = "";
                string newEmail = "";
                string newPassword = "";

                if (data.ContainsKey("username") && data["username"].ValueKind == JsonValueKind.String)
                    newUsername = data["username"].GetString()?.Trim() ?? "";

                if (data.ContainsKey("email") && data["email"].ValueKind == JsonValueKind.String)
                    newEmail = data["email"].GetString()?.Trim() ?? "";

                if (data.ContainsKey("password") && data["password"].ValueKind == JsonValueKind.String)
                    newPassword = data["password"].GetString() ?? "";

                if (string.IsNullOrWhiteSpace(newUsername) || string.IsNullOrWhiteSpace(newEmail))
                {
                    return Json(new { success = false, error = "Username and email are required." });
                }

                if (await _context.Users.AnyAsync(u => u.Email == newEmail && u.Id != user.Id))
                {
                    return Json(new { success = false, error = "Email already in use." });
                }

                if (await _context.Users.AnyAsync(u => u.Username == newUsername && u.Id != user.Id))
                {
                    return Json(new { success = false, error = "Username already in use." });
                }

                user.Username = newUsername;
                user.Email = newEmail;

                if (!string.IsNullOrWhiteSpace(newPassword))
                {
                    user.SetPassword(newPassword);
                }

                await _context.SaveChangesAsync();

                HttpContext.Session.SetString("Username", newUsername);
                HttpContext.Session.SetString("UserEmail", newEmail);

                return Json(new { success = true });
            }
            catch (Exception e)
            {
                Console.WriteLine($"[ACCOUNT UPDATE ERROR] {e}");
                return Json(new { success = false, error = "Failed to update account. Please try again." });
            }
        }

        [HttpPost("account-info/pfp")]
        public async Task<IActionResult> UpdateProfilePicture(IFormFile pfp)
        {
            try
            {
                var user = UserHelper.GetCurrentUser(HttpContext, _context);
                if (user == null)
                {
                    return Unauthorized(new { success = false, error = "Authentication required." });
                }

                if (pfp == null || pfp.Length == 0)
                {
                    return Json(new { success = false, error = "No file uploaded." });
                }

                Console.WriteLine($"Received file: {pfp.FileName}, Size: {pfp.Length}, Type: {pfp.ContentType}");

                var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/gif" };
                if (!allowedTypes.Contains(pfp.ContentType.ToLower()))
                {
                    return Json(new { success = false, error = "Only image files (JPEG, PNG, GIF) are allowed." });
                }

                if (pfp.Length > 5 * 1024 * 1024)
                {
                    return Json(new { success = false, error = "File size must be less than 5MB." });
                }

                var pfpDir = Path.Combine(_env.WebRootPath, "assets", "pfp");
                Directory.CreateDirectory(pfpDir);

                if (user.Pfp != "assets/pfp/default.jpeg" && !string.IsNullOrEmpty(user.Pfp))
                {
                    var oldPfpPath = Path.Combine(_env.WebRootPath, user.Pfp.Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(oldPfpPath))
                    {
                        System.IO.File.Delete(oldPfpPath);
                        Console.WriteLine($"Deleted old profile picture: {oldPfpPath}");
                    }
                }

                var fileExtension = Path.GetExtension(pfp.FileName).ToLower();
                var fileName = $"{user.Id}_{DateTime.Now.Ticks}{fileExtension}";
                var pfpPath = Path.Combine("assets", "pfp", fileName);
                var absPfpPath = Path.Combine(_env.WebRootPath, pfpPath);

                using (var stream = new FileStream(absPfpPath, FileMode.Create))
                {
                    await pfp.CopyToAsync(stream);
                }

                Console.WriteLine($"Saved new profile picture to: {absPfpPath}");

                user.Pfp = pfpPath.Replace('\\', '/');
                await _context.SaveChangesAsync();

                HttpContext.Session.SetString("UserPfp", user.Pfp);

                return Json(new { success = true, pfp = user.Pfp });
            }
            catch (Exception e)
            {
                Console.WriteLine($"[PFP UPDATE ERROR] {e}");
                return Json(new { success = false, error = "Failed to update profile picture. Please try again." });
            }
        }

        [HttpPost("account/delete")]
        public async Task<IActionResult> DeleteAccount()
        {
            var user = UserHelper.GetCurrentUser(HttpContext, _context);
            if (user == null)
            {
                return Unauthorized(new { success = false, error = "Authentication required." });
            }

            try
            {
                string requestBody = await new StreamReader(Request.Body).ReadToEndAsync();
                var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(requestBody);

                if (data == null || !data.ContainsKey("password"))
                {
                    return Json(new { success = false, error = "Password is required to delete account." });
                }

                string password = "";
                if (data["password"].ValueKind == JsonValueKind.String)
                    password = data["password"].GetString() ?? "";

                if (string.IsNullOrWhiteSpace(password))
                {
                    return Json(new { success = false, error = "Password is required to delete account." });
                }

                if (!user.CheckPassword(password))
                {
                    return Json(new { success = false, error = "Incorrect password." });
                }

                using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    if (user.Pfp != "assets/pfp/default.jpeg" && !string.IsNullOrEmpty(user.Pfp))
                    {
                        var pfpPath = Path.Combine(_env.WebRootPath, user.Pfp.Replace('/', Path.DirectorySeparatorChar));
                        if (System.IO.File.Exists(pfpPath))
                        {
                            System.IO.File.Delete(pfpPath);
                        }
                    }

                    _context.Users.Remove(user);
                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    UserHelper.ClearCurrentUser(HttpContext);

                    return Json(new
                    {
                        success = true,
                        message = "Your account has been permanently deleted. We're sorry to see you go!"
                    });
                }
                catch (Exception)
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"[ACCOUNT DELETE ERROR] {e}");
                return Json(new { success = false, error = "Failed to delete account. Please try again later." });
            }
        }
    }
}