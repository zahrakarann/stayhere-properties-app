using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

namespace StayHereProperties.Controllers
{
    public class ChatbotController : Controller
    {
        // Chatbot main page
        public IActionResult Index()
        {
            // Demo chat messages
            var messages = new List<dynamic>
            {
                new { Sender = "Bot", Message = "Hello! How can I assist you today?" }
            };

            ViewBag.Messages = messages;
            return View();
        }

        // Send message (demo)
        [HttpPost]
        public IActionResult SendMessage(string message)
        {
            if (!string.IsNullOrEmpty(message))
            {
                // Add user message
                var messages = ViewBag.Messages as List<dynamic> ?? new List<dynamic>();
                messages.Add(new { Sender = "User", Message = message });

                // Simulate bot response
                messages.Add(new { Sender = "Bot", Message = "Thanks, we received your message. We'll get back to you shortly." });
                ViewBag.Messages = messages;
            }

            return View("Index");
        }
    }
}
