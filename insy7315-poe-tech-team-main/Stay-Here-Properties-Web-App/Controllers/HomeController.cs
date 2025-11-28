using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using Google.Cloud.Firestore;
using System.IO;

namespace StayHereProperties.Controllers
{
    public class HomeController : Controller
    {
        private readonly FirestoreDb _firestoreDb;

        public HomeController()
        {
            string pathToJson = Path.Combine(Directory.GetCurrentDirectory(), "firebase-service-account.json");
            if (!System.IO.File.Exists(pathToJson))
            {
                pathToJson = Path.Combine(Directory.GetCurrentDirectory(), "serviceAccountKey.json");
            }
            Environment.SetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS", pathToJson);
            _firestoreDb = FirestoreDb.Create("stayhere-dev-d314f");
        }

        public async Task<IActionResult> Index()
        {
            // Get role from session first
            var userRole = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userRole) && User.Identity.IsAuthenticated)
            {
                userRole = User.Identity.Name;
            }

            if (string.IsNullOrEmpty(userRole))
            {
                userRole = "ProspectiveTenant"; // default role
            }

            // Define allowed tiles per role
            var allowedTiles = userRole switch
            {
                "Admin" => new List<string> { "Properties", "Leases", "Maintenance", "Reports", "UserManagement", "Communication", "Chatbot" },
                "PropertyManager" => new List<string> { "Properties", "Leases", "Maintenance", "Communication" }, // NO TaskBoard, NO Chatbot
                "Tenant" => new List<string> { "Leases", "Maintenance", "Chatbot" },
                "Caretaker" => new List<string> { "Maintenance", "TaskBoard" },
                "ProspectiveTenant" => new List<string> { "Properties" },
                _ => new List<string>() // no tiles
            };

            // Load dashboard totals from Firestore
            try
            {
                // Get total users
                var usersRef = _firestoreDb.Collection("users");
                var usersSnapshot = await usersRef.GetSnapshotAsync();
                var totalUsers = usersSnapshot.Documents.Count;

                // Get total properties
                var propertiesRef = _firestoreDb.Collection("properties");
                var propertiesSnapshot = await propertiesRef.GetSnapshotAsync();
                var totalProperties = propertiesSnapshot.Documents.Count;

                // Get total leases
                var leasesRef = _firestoreDb.Collection("leases");
                var leasesSnapshot = await leasesRef.GetSnapshotAsync();
                var totalLeases = leasesSnapshot.Documents.Count;

                // Calculate occupancy rate (active leases / total properties)
                var activeLeases = 0;
                foreach (var doc in leasesSnapshot.Documents)
                {
                    var status = doc.ContainsField("Status") ? doc.GetValue<string>("Status") : "";
                    if (status == "Active")
                    {
                        activeLeases++;
                    }
                }
                var occupancyRate = totalProperties > 0 ? (double)activeLeases / totalProperties * 100 : 0;

                // Get total reports
                var reportsRef = _firestoreDb.Collection("reports");
                var reportsSnapshot = await reportsRef.GetSnapshotAsync();
                var totalReports = reportsSnapshot.Documents.Count;

                ViewBag.TotalUsers = totalUsers;
                ViewBag.TotalProperties = totalProperties;
                ViewBag.TotalLeases = totalLeases;
                ViewBag.ActiveLeases = activeLeases;
                ViewBag.OccupancyRate = Math.Round(occupancyRate, 1);
                ViewBag.TotalReports = totalReports;
            }
            catch (Exception ex)
            {
                // If collections don't exist yet, set defaults
                ViewBag.TotalUsers = 0;
                ViewBag.TotalProperties = 0;
                ViewBag.TotalLeases = 0;
                ViewBag.ActiveLeases = 0;
                ViewBag.OccupancyRate = 0;
                ViewBag.TotalReports = 0;
            }

            ViewBag.UserRole = userRole;
            ViewBag.AllowedTiles = allowedTiles;

            return View();
        }

        // Demo mode simulation
        public IActionResult SimulateRole(string role)
        {
            if (!string.IsNullOrEmpty(role))
            {
                HttpContext.Session.SetString("UserRole", role.Trim());
                TempData["AlertMessage"] = $"Demo mode: Acting as {role}.";
            }
            return RedirectToAction("Index");
        }

        public IActionResult ClearDemo()
        {
            HttpContext.Session.Remove("UserRole");
            TempData["AlertMessage"] = "Demo mode cleared. Using real authentication.";
            return RedirectToAction("Index");
        }
    }
}
