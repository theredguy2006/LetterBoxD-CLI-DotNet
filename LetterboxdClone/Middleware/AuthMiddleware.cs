using LetterboxdClone.Data;
using LetterboxdClone.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LetterboxdClone.Middleware
{
    // Custom attribute for requiring login (like @custom_login_required in Django)
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
    public class CustomLoginRequiredAttribute : Attribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var userEmail = context.HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail))
            {
                // Check if it's an API request
                if (context.HttpContext.Request.Path.StartsWithSegments("/api"))
                {
                    context.Result = new JsonResult(new { error = "Authentication required" })
                    {
                        StatusCode = 401
                    };
                }
                else
                {
                    context.Result = new RedirectResult("/login");
                }
            }
        }
    }

    // Helper class for getting current user
    public static class UserHelper
    {
        public static UsersData? GetCurrentUser(HttpContext httpContext, ApplicationDbContext dbContext)
        {
            var userEmail = httpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail))
                return null;

            return dbContext.Users.FirstOrDefault(u => u.Email == userEmail);
        }

        public static int? GetCurrentUserId(HttpContext httpContext)
        {
            var userId = httpContext.Session.GetInt32("UserId");
            return userId;
        }

        public static void SetCurrentUser(HttpContext httpContext, UsersData user, bool keepSignedIn = false)
        {
            httpContext.Session.SetInt32("UserId", user.Id);
            httpContext.Session.SetString("Username", user.Username);
            httpContext.Session.SetString("UserEmail", user.Email);
            httpContext.Session.SetString("UserPfp", user.Pfp);

            if (keepSignedIn)
            {
                httpContext.Session.SetInt32("KeepSignedIn", 1);
                // Session timeout already set in Program.cs to 14 days
            }
        }

        public static void ClearCurrentUser(HttpContext httpContext)
        {
            httpContext.Session.Clear();
        }
    }
}