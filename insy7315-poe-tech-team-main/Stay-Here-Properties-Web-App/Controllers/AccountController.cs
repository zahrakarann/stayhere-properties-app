using Microsoft.AspNetCore.Mvc;

namespace StayHereProperties.Controllers
{
    public class AccountController : Controller
    {
        private const string RoleSessionKey = "UserRole";

        // Demo role simulation for presentation purposes
        public IActionResult SimulateRole(string role)
        {
            if (!string.IsNullOrEmpty(role))
            {
                HttpContext.Session.SetString(RoleSessionKey, role);
                TempData["AlertMessage"] = $"Demo mode: Acting as {role}.";
            }
            return RedirectToAction("Index", "Home");
        }

        public IActionResult ClearDemo()
        {
            HttpContext.Session.Remove(RoleSessionKey);
            TempData["AlertMessage"] = "Demo mode cleared. Using real authentication.";
            return RedirectToAction("Index", "Home");
        }

        // Simple redirects to the actual Identity pages
        public IActionResult Login()
        {
            return RedirectToPage("/Account/Login", new { area = "Identity" });
        }

        public IActionResult Register()
        {
            return RedirectToPage("/Account/Register", new { area = "Identity" });
        }

        public IActionResult Logout()
        {
            // Clear demo session first
            HttpContext.Session.Remove(RoleSessionKey);
            return RedirectToPage("/Account/Logout", new { area = "Identity" });
        }

        // Helper method for the Layout to get current role
        [NonAction]
        public static string GetCurrentRole(Microsoft.AspNetCore.Http.HttpContext context)
        {
            // Return demo role if present
            var role = context.Session.GetString(RoleSessionKey);

            // If not demo, return null (real authentication will be handled differently)
            return role;
        }
    }
}
