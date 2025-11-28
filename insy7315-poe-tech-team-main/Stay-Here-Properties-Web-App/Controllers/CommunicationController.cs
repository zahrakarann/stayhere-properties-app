using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

namespace StayHereProperties.Controllers
{
    public class CommunicationController : Controller
    {
        // Main console
        public IActionResult Index()
        {
            return View();
        }

        // Messages page
        public IActionResult Messaging()
        {
            return View(); // list of messages
        }

        // Broadcast page
        public IActionResult Broadcast()
        {
            return View(); // form to send broadcast
        }

        [HttpPost]
        public IActionResult SendBroadcast(string title, string message, string[] recipients)
        {
            // TODO: integrate email, chat, or notification logic
            // For now just return success
            return Json(new { success = true, sentTo = recipients });
        }

        // Escalations page
        public IActionResult Escalations()
        {
            var escalations = new List<dynamic>
            {
                new { Tenant = "JaneDoe", Issue = "Maintenance not resolved", Date = "2025-09-11", Status = "Pending" },
                new { Tenant = "JohnSmith", Issue = "Payment confirmation", Date = "2025-09-10", Status = "Resolved" }
            };
            ViewBag.Escalations = escalations;
            return View();
        }
    }
}
