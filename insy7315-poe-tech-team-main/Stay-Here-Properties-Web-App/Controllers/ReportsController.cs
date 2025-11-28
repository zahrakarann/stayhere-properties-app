using Microsoft.AspNetCore.Mvc;
using StayHereProperties.Models;
using Google.Cloud.Firestore;
using System.IO;
using System.ComponentModel.DataAnnotations;

namespace StayHereProperties.Controllers
{
    public class ReportsController : Controller
    {
        private readonly FirestoreDb _firestoreDb;

        public ReportsController()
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
            // Add report type and date range parameters for filtering
            ViewBag.ReportType = HttpContext.Request.Query["reportType"].ToString();
            ViewBag.StartDate = HttpContext.Request.Query["startDate"].ToString();
            ViewBag.EndDate = HttpContext.Request.Query["endDate"].ToString();

            // Default date range: current month
            if (string.IsNullOrEmpty(ViewBag.StartDate))
            {
                ViewBag.StartDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).ToString("yyyy-MM-dd");
            }
            if (string.IsNullOrEmpty(ViewBag.EndDate))
            {
                ViewBag.EndDate = DateTime.Now.ToString("yyyy-MM-dd");
            }

            // Load reports from Firestore
            var reportsList = new List<Report>();
            try
            {
                var reportsRef = _firestoreDb.Collection("reports");
                var snapshot = await reportsRef.OrderByDescending("CreatedAt").GetSnapshotAsync();

                foreach (var doc in snapshot.Documents)
                {
                    var report = new Report
                    {
                        Id = doc.Id,
                        Title = doc.ContainsField("Title") ? doc.GetValue<string>("Title") : "",
                        Type = doc.ContainsField("Type") ? doc.GetValue<string>("Type") : "",
                        Format = doc.ContainsField("Format") ? doc.GetValue<string>("Format") : "",
                        GeneratedBy = doc.ContainsField("GeneratedBy") ? doc.GetValue<string>("GeneratedBy") : "",
                        FilePath = doc.ContainsField("FilePath") ? doc.GetValue<string>("FilePath") : "",
                        Size = doc.ContainsField("Size") ? doc.GetValue<double>("Size") : 0,
                        CreatedAt = doc.ContainsField("CreatedAt") ? doc.GetValue<Timestamp>("CreatedAt") : Timestamp.FromDateTime(DateTime.UtcNow),
                        Dates = doc.ContainsField("Dates") ? doc.GetValue<Dictionary<string, Timestamp>>("Dates") : new Dictionary<string, Timestamp>()
                    };
                    reportsList.Add(report);
                }

                // Calculate statistics
                ViewBag.TotalReports = reportsList.Count;
                ViewBag.AnnualRevenue = "R 480K"; // This would be calculated from actual data
                ViewBag.OccupancyRate = "92%"; // This would be calculated from actual data
                ViewBag.AvgResponseTime = "24h"; // This would be calculated from actual data
            }
            catch (Exception ex)
            {
                ViewBag.TotalReports = 0;
                ViewBag.AnnualRevenue = "R 0";
                ViewBag.OccupancyRate = "0%";
                ViewBag.AvgResponseTime = "0h";
            }

            return View(reportsList);
        }

        [HttpGet]
        public IActionResult Generate()
        {
            // Check if user has permission to generate reports
            var userRole = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(userRole) && !User.Identity.IsAuthenticated)
            {
                TempData["AlertMessage"] = "Please log in to generate reports.";
                return RedirectToAction("Index");
            }

            // Pre-populate with default date range
            ViewBag.DefaultStartDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1).ToString("yyyy-MM-dd");
            ViewBag.DefaultEndDate = DateTime.Now.ToString("yyyy-MM-dd");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(IFormCollection form)
        {
            try
            {
                // Validation
                var reportType = form["ReportType"].ToString();
                var reportFormat = form["ReportFormat"].ToString();
                var startDateStr = form["StartDate"].ToString();
                var endDateStr = form["EndDate"].ToString();
                var reportTitle = form["ReportName"].ToString();
                var propertyFilter = form["PropertyFilter"].ToString();

                // Validate required fields
                if (string.IsNullOrEmpty(reportType))
                {
                    TempData["AlertMessage"] = "Report type is required.";
                    TempData["AlertType"] = "danger";
                    return RedirectToAction("Generate");
                }

                if (string.IsNullOrEmpty(reportFormat))
                {
                    reportFormat = "PDF"; // Default format
                }

                if (string.IsNullOrEmpty(reportTitle))
                {
                    reportTitle = $"{reportType} Report - {DateTime.Now:MMM yyyy}";
                }

                // Validate date range
                if (string.IsNullOrEmpty(startDateStr) || string.IsNullOrEmpty(endDateStr))
                {
                    TempData["AlertMessage"] = "Start date and end date are required.";
                    TempData["AlertType"] = "danger";
                    return RedirectToAction("Generate");
                }

                if (!DateTime.TryParse(startDateStr, out DateTime startDate) || !DateTime.TryParse(endDateStr, out DateTime endDate))
                {
                    TempData["AlertMessage"] = "Invalid date format.";
                    TempData["AlertType"] = "danger";
                    return RedirectToAction("Generate");
                }

                if (startDate > endDate)
                {
                    TempData["AlertMessage"] = "Start date must be before end date.";
                    TempData["AlertType"] = "danger";
                    return RedirectToAction("Generate");
                }

                // Get current user ID (from session or authentication)
                var userId = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userId))
                {
                    userId = User.Identity?.Name ?? "system";
                }

                // Create report document
                var report = new Dictionary<string, object>
                {
                    { "Title", reportTitle },
                    { "Type", reportType },
                    { "Format", reportFormat },
                    { "GeneratedBy", userId },
                    { "CreatedAt", Timestamp.FromDateTime(DateTime.UtcNow) },
                    { "Dates", new Dictionary<string, Timestamp>
                        {
                            { "start", Timestamp.FromDateTime(startDate.ToUniversalTime()) },
                            { "end", Timestamp.FromDateTime(endDate.ToUniversalTime()) }
                        }
                    },
                    { "FilePath", $"/reports/{Guid.NewGuid()}.{reportFormat.ToLower()}" },
                    { "Size", 0 } // Will be updated when file is actually generated
                };

                // Save to Firestore
                var reportsRef = _firestoreDb.Collection("reports");
                var docRef = await reportsRef.AddAsync(report);

                TempData["AlertMessage"] = $"Report '{reportTitle}' generated successfully!";
                TempData["AlertType"] = "success";
                TempData["GeneratedReportId"] = docRef.Id;

                // Store parameters for download
                HttpContext.Session.SetString("LastReportType", reportType);
                HttpContext.Session.SetString("LastStartDate", startDateStr);
                HttpContext.Session.SetString("LastEndDate", endDateStr);
            }
            catch (Exception ex)
            {
                TempData["AlertMessage"] = $"Error generating report: {ex.Message}";
                TempData["AlertType"] = "danger";
            }

            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult Download()
        {
            // Check if a report was actually generated
            if (TempData["GeneratedReport"] == null)
            {
                TempData["AlertMessage"] = "Please generate a report first before downloading.";
                TempData["AlertType"] = "warning";
                return RedirectToAction("Index");
            }

            try
            {
                var reportType = HttpContext.Session.GetString("LastReportType");
                var startDate = HttpContext.Session.GetString("LastStartDate");
                var endDate = HttpContext.Session.GetString("LastEndDate");

                // Simulate file download
                TempData["AlertMessage"] = $"Downloading {reportType} report for {startDate} to {endDate}";
                TempData["AlertType"] = "info";

                // In a real application, you would return a FileResult here:
                // return File(reportBytes, "application/pdf", $"Report-{DateTime.Now:yyyyMMdd}.pdf");
            }
            catch
            {
                TempData["AlertMessage"] = "Error preparing report for download.";
                TempData["AlertType"] = "danger";
            }

            return RedirectToAction("Index");
        }

        // View report details
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                TempData["AlertMessage"] = "Report ID is required.";
                return RedirectToAction("Index");
            }

            try
            {
                var reportRef = _firestoreDb.Collection("reports").Document(id);
                var snapshot = await reportRef.GetSnapshotAsync();

                if (!snapshot.Exists)
                {
                    TempData["AlertMessage"] = "Report not found.";
                    return RedirectToAction("Index");
                }

                var report = new Report
                {
                    Id = snapshot.Id,
                    Title = snapshot.ContainsField("Title") ? snapshot.GetValue<string>("Title") : "",
                    Type = snapshot.ContainsField("Type") ? snapshot.GetValue<string>("Type") : "",
                    Format = snapshot.ContainsField("Format") ? snapshot.GetValue<string>("Format") : "",
                    GeneratedBy = snapshot.ContainsField("GeneratedBy") ? snapshot.GetValue<string>("GeneratedBy") : "",
                    FilePath = snapshot.ContainsField("FilePath") ? snapshot.GetValue<string>("FilePath") : "",
                    Size = snapshot.ContainsField("Size") ? snapshot.GetValue<double>("Size") : 0,
                    CreatedAt = snapshot.ContainsField("CreatedAt") ? snapshot.GetValue<Timestamp>("CreatedAt") : Timestamp.FromDateTime(DateTime.UtcNow),
                    Dates = snapshot.ContainsField("Dates") ? snapshot.GetValue<Dictionary<string, Timestamp>>("Dates") : new Dictionary<string, Timestamp>()
                };

                ViewBag.ReportType = report.Type;
                ViewBag.ReportTitle = report.Title;
                ViewBag.Report = report;

                return View("ReportDetail", report);
            }
            catch (Exception ex)
            {
                TempData["AlertMessage"] = $"Error loading report: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // Add specific report types
        public IActionResult Financial()
        {
            ViewBag.ReportType = "Financial";
            ViewBag.ReportTitle = "Financial Summary Report";
            return View("ReportDetail");
        }

        public IActionResult Occupancy()
        {
            ViewBag.ReportType = "Occupancy";
            ViewBag.ReportTitle = "Occupancy Rate Report";
            return View("ReportDetail");
        }

        public IActionResult Maintenance()
        {
            ViewBag.ReportType = "Maintenance";
            ViewBag.ReportTitle = "Maintenance Performance Report";
            return View("ReportDetail");
        }

        public IActionResult LeaseExpirations()
        {
            ViewBag.ReportType = "LeaseExpirations";
            ViewBag.ReportTitle = "Lease Expiration Report";
            return View("ReportDetail");
        }

        // Quick report actions
        public async Task<IActionResult> QuickMonthly()
        {
            try
            {
                // Generate a quick monthly report
                var firstDayOfMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                var endOfMonth = DateTime.Now;

                // Get current user ID
                var userId = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(userId))
                {
                    userId = User.Identity?.Name ?? "system";
                }

                var report = new Dictionary<string, object>
                {
                    { "Title", $"Monthly Summary Report - {DateTime.Now:MMM yyyy}" },
                    { "Type", "Monthly Summary" },
                    { "Format", "PDF" },
                    { "GeneratedBy", userId },
                    { "CreatedAt", Timestamp.FromDateTime(DateTime.UtcNow) },
                    { "Dates", new Dictionary<string, Timestamp>
                        {
                            { "start", Timestamp.FromDateTime(firstDayOfMonth.ToUniversalTime()) },
                            { "end", Timestamp.FromDateTime(endOfMonth.ToUniversalTime()) }
                        }
                    },
                    { "FilePath", $"/reports/monthly-{DateTime.Now:yyyyMM}.pdf" },
                    { "Size", 0 }
                };

                var reportsRef = _firestoreDb.Collection("reports");
                await reportsRef.AddAsync(report);

                TempData["AlertMessage"] = "Monthly report generated successfully!";
                TempData["AlertType"] = "success";
            }
            catch (Exception ex)
            {
                TempData["AlertMessage"] = $"Error generating monthly report: {ex.Message}";
                TempData["AlertType"] = "danger";
            }

            return RedirectToAction("Index");
        }
    }
}