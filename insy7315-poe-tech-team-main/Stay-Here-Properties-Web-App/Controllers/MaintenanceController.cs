using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using StayHereProperties.Models;
using StayHereProperties.Services;

namespace StayHereProperties.Controllers
{
    public class MaintenanceController : Controller
    {
        private readonly MaintenanceService _maintenanceService;
        private readonly PropertyService _propertyService;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<MaintenanceController> _logger;

        public MaintenanceController(
            MaintenanceService maintenanceService,
            PropertyService propertyService,
            IWebHostEnvironment environment,
            ILogger<MaintenanceController> logger)
        {
            _maintenanceService = maintenanceService;
            _propertyService = propertyService;
            _environment = environment;
            _logger = logger;
        }

        // GET: Maintenance/Index - Dashboard View
        public async Task<IActionResult> Index(string? status, string? urgency, string? propertyId, string? category)
        {
            try
            {
                _logger.LogInformation("Loading maintenance dashboard");

                // REMOVED ROLE FILTERING - Show all tickets for demo/testing
                // Pass null for userId and role to get ALL tickets
                List<MaintenanceTicket> tickets;
                try
                {
                    tickets = await _maintenanceService.GetTicketsAsync(null, null);
                    _logger.LogInformation($"✅ Fetched {tickets.Count} tickets from Firestore");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error fetching tickets from MaintenanceService");
                    tickets = new List<MaintenanceTicket>();
                }

                _logger.LogInformation($"📊 Tickets BEFORE filters: {tickets.Count}");

                // Apply filters if provided
                if (!string.IsNullOrEmpty(category))
                {
                    tickets = tickets.Where(t => t.Category == category).ToList();
                    _logger.LogInformation($"🔍 After category filter '{category}': {tickets.Count}");
                }

                if (!string.IsNullOrEmpty(status))
                {
                    tickets = tickets.Where(t => t.Status == status).ToList();
                    _logger.LogInformation($"🔍 After status filter '{status}': {tickets.Count}");
                }

                if (!string.IsNullOrEmpty(urgency))
                {
                    tickets = tickets.Where(t => t.Urgency == urgency).ToList();
                    _logger.LogInformation($"🔍 After urgency filter '{urgency}': {tickets.Count}");
                }

                if (!string.IsNullOrEmpty(propertyId))
                {
                    tickets = tickets.Where(t => t.PropertyId == propertyId).ToList();
                    _logger.LogInformation($"🔍 After property filter '{propertyId}': {tickets.Count}");
                }

                _logger.LogInformation($"📊 Tickets AFTER all filters: {tickets.Count}");

                // Build dashboard ViewModel with statistics
                var model = new MaintenanceDashboardViewModel
                {
                    Tickets = tickets,
                    TotalRequests = tickets.Count,
                    ActiveRequests = tickets.Count(t => t.Status == "In Progress" || t.Status == "Pending"),
                    ResolvedRequests = tickets.Count(t => t.Status == "Resolved"),
                    HighPriorityRequests = tickets.Count(t => t.Urgency == "High" || t.Urgency == "Emergency")
                };

                _logger.LogInformation($"📈 Stats - Total: {model.TotalRequests}, Active: {model.ActiveRequests}, Resolved: {model.ResolvedRequests}");

                // Populate property dropdown for filtering
                try
                {
                    var properties = await _propertyService.GetAllPropertiesAsync();
                    _logger.LogInformation($"🏢 Fetched {properties.Count} properties");
                    ViewBag.Properties = new SelectList(properties, "Id", "PropertyName");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ Error fetching properties from PropertyService");
                    ViewBag.Properties = new SelectList(new List<Property>(), "Id", "PropertyName");
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Critical error in maintenance dashboard");
                TempData["AlertMessage"] = $"Error loading maintenance dashboard: {ex.Message}";
                TempData["AlertType"] = "danger";

                // Return empty model to prevent view crash
                return View(new MaintenanceDashboardViewModel
                {
                    Tickets = new List<MaintenanceTicket>()
                });
            }
        }

        // GET: Maintenance/Create - Show form
        public async Task<IActionResult> Create()
        {
            try
            {
                // Fetch all properties for dropdown
                var properties = await _propertyService.GetAllPropertiesAsync();

                // Create ViewModel with properties list
                var model = new CreateTicketViewModel
                {
                    Properties = properties.Select(p => new SelectListItem
                    {
                        Value = p.Id,
                        Text = p.PropertyName
                    }).ToList()
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create maintenance form");
                TempData["AlertMessage"] = "Error loading form. Please try again.";
                TempData["AlertType"] = "danger";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Maintenance/Create - Process form submission
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateTicketViewModel model)
        {
            _logger.LogInformation("=== CREATE TICKET START ===");
            _logger.LogInformation($"PropertyId: {model.PropertyId}");
            _logger.LogInformation($"UnitId: {model.UnitId}");
            _logger.LogInformation($"Category: {model.Category}");
            _logger.LogInformation($"ModelState Valid: {ModelState.IsValid}");

            // If validation fails, reload form with existing data
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("❌ Model validation failed");
                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    _logger.LogWarning($"Validation error: {error.ErrorMessage}");
                }

                try
                {
                    var properties = await _propertyService.GetAllPropertiesAsync();
                    model.Properties = properties.Select(p => new SelectListItem
                    {
                        Value = p.Id,
                        Text = p.PropertyName
                    }).ToList();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error reloading properties after validation failure");
                }

                return View(model);
            }

            try
            {
                // Get property details using PropertyService
                var property = await _propertyService.GetPropertyByIdAsync(model.PropertyId);
                _logger.LogInformation($"Property found: {property?.PropertyName}");

                // Get unit details using PropertyService
                var units = await _propertyService.GetUnitsByPropertyIdAsync(model.PropertyId);
                var unit = units.FirstOrDefault(u => u.Id == model.UnitId);
                _logger.LogInformation($"Unit found: {unit?.UnitNumber}");

                // Convert ViewModel to domain model
                var ticket = new MaintenanceTicket
                {
                    // Property & Unit Info
                    PropertyId = model.PropertyId,
                    PropertyName = property?.PropertyName ?? "Unknown Property",
                    UnitId = model.UnitId,
                    UnitNumber = unit?.UnitNumber ?? "Unknown Unit",

                    // Issue Details
                    Category = model.Category,
                    Urgency = model.Urgency,
                    Title = model.IssueTitle,
                    Description = model.Description,
                    ContactNumber = model.ContactNumber,
                    EmergencyAccess = model.EmergencyAccess,

                    // User Info - DEMO MODE (no authentication required)
                    TenantId = "demo_user",
                    TenantName = "Demo User",

                    // Status & Timestamps
                    Status = "Pending",
                    ReportedDate = DateTime.UtcNow,

                    // Initialize collections
                    PhotoUrls = new List<string>(),
                    History = new List<TicketHistory>()
                };

                // Handle photo uploads if provided
                if (model.IssuePhotos != null && model.IssuePhotos.Any())
                {
                    _logger.LogInformation($"Uploading {model.IssuePhotos.Count} photos");
                    ticket.PhotoUrls = await UploadPhotosAsync(model.IssuePhotos);
                }

                // Add initial history entry
                ticket.History.Add(new TicketHistory
                {
                    Action = "Ticket Created",
                    Description = $"Maintenance request submitted for {ticket.Category} issue",
                    Timestamp = DateTime.UtcNow,
                    PerformedBy = ticket.TenantName
                });

                // Save to Firestore using MaintenanceService
                _logger.LogInformation("💾 Saving ticket to Firestore...");
                var ticketId = await _maintenanceService.CreateTicketAsync(ticket);
                _logger.LogInformation($"✅ Ticket saved successfully! ID: {ticketId}");

                // Set success message
                TempData["AlertMessage"] = $"Maintenance request submitted successfully! Ticket ID: #{ticketId.Substring(0, 8)}";
                TempData["AlertType"] = "success";

                _logger.LogInformation("🔄 Redirecting to Index...");
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Error creating maintenance ticket");

                TempData["AlertMessage"] = $"Error submitting maintenance request: {ex.Message}";
                TempData["AlertType"] = "danger";

                // Reload form
                try
                {
                    var properties = await _propertyService.GetAllPropertiesAsync();
                    model.Properties = properties.Select(p => new SelectListItem
                    {
                        Value = p.Id,
                        Text = p.PropertyName
                    }).ToList();
                }
                catch (Exception loadEx)
                {
                    _logger.LogError(loadEx, "Error reloading properties after create failure");
                }

                return View(model);
            }
        }

        // GET: Maintenance/Details/id - View single ticket
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                TempData["AlertMessage"] = "Invalid ticket ID.";
                TempData["AlertType"] = "warning";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var ticket = await _maintenanceService.GetTicketByIdAsync(id);

                if (ticket == null)
                {
                    TempData["AlertMessage"] = "Maintenance ticket not found.";
                    TempData["AlertType"] = "warning";
                    return RedirectToAction(nameof(Index));
                }

                return View(ticket);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading ticket details for {id}");
                TempData["AlertMessage"] = "Error loading ticket details. Please try again.";
                TempData["AlertType"] = "danger";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Maintenance/MyTasks - Caretaker's assigned tasks
        public async Task<IActionResult> MyTasks(string? status, string? urgency)
        {
            try
            {
                // DEMO MODE - Show all tickets (in real app, filter by caretaker ID)
                var tickets = await _maintenanceService.GetTicketsAsync(null, null);

                // Apply filters
                if (!string.IsNullOrEmpty(status))
                    tickets = tickets.Where(t => t.Status == status).ToList();

                if (!string.IsNullOrEmpty(urgency))
                    tickets = tickets.Where(t => t.Urgency == urgency).ToList();

                return View(tickets);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading caretaker tasks");
                TempData["AlertMessage"] = "Error loading your tasks. Please try again.";
                TempData["AlertType"] = "danger";
                return View(new List<MaintenanceTicket>());
            }
        }

        // POST: AJAX endpoint to update ticket status
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(string id, string status)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(status))
            {
                return BadRequest(new { success = false, message = "Invalid parameters" });
            }

            try
            {
                await _maintenanceService.UpdateStatusAsync(id, status, "demo_user", "Demo User");

                return Ok(new { success = true, message = $"Status updated to {status}" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating status for ticket {id}");
                return StatusCode(500, new { success = false, message = "Error updating status. Please try again." });
            }
        }

        // GET: AJAX endpoint to fetch units by property ID
        [HttpGet]
        public async Task<JsonResult> GetUnits(string propertyId)
        {
            try
            {
                if (string.IsNullOrEmpty(propertyId))
                {
                    return Json(new List<object>());
                }

                // Fetch units using PropertyService
                var units = await _propertyService.GetUnitsByPropertyIdAsync(propertyId);

                // Return simplified unit data for dropdown
                var unitList = units.Select(u => new
                {
                    id = u.Id,
                    number = u.UnitNumber,
                    status = u.Status
                }).ToList();

                _logger.LogInformation($"Returning {unitList.Count} units for property {propertyId}");
                return Json(unitList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error fetching units for property {propertyId}");
                return Json(new List<object>());
            }
        }

        // Helper method to upload photos to server
        private async Task<List<string>> UploadPhotosAsync(List<IFormFile> files)
        {
            var uploadedPaths = new List<string>();
            var uploadFolder = Path.Combine(_environment.WebRootPath, "uploads", "maintenance");

            try
            {
                // Create directory if it doesn't exist
                Directory.CreateDirectory(uploadFolder);

                foreach (var file in files)
                {
                    if (file != null && file.Length > 0)
                    {
                        // Generate unique filename
                        var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
                        var filePath = Path.Combine(uploadFolder, uniqueFileName);

                        // Save file to disk
                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        // Store relative path for web access
                        uploadedPaths.Add($"/uploads/maintenance/{uniqueFileName}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading maintenance photos");
            }

            return uploadedPaths;
        }
    }
}

//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using StayHereProperties.Models;
//using StayHereProperties.Services;

//namespace StayHereProperties.Controllers
//{
//    public class MaintenanceController : Controller
//    {
//        private readonly MaintenanceService _maintenanceService;
//        private readonly PropertyService _propertyService;
//        private readonly IWebHostEnvironment _environment;
//        private readonly ILogger<MaintenanceController> _logger;

//        public MaintenanceController(
//            MaintenanceService maintenanceService,
//            PropertyService propertyService,
//            IWebHostEnvironment environment,
//            ILogger<MaintenanceController> logger)
//        {
//            _maintenanceService = maintenanceService;
//            _propertyService = propertyService;
//            _environment = environment;
//            _logger = logger;
//        }

//        // GET: Maintenance/Index - Dashboard View
//        public async Task<IActionResult> Index(string? status, string? urgency, string? propertyId, string? category)
//        {
//            try
//            {
//                _logger.LogInformation("Loading maintenance dashboard");

//                // Get current user info (replace with actual authentication)
//                var userId = User.Identity?.Name ?? "demo_user";
//                var userRole = HttpContext.Session.GetString("UserRole") ?? "Manager";

//                _logger.LogInformation($"User: {userId}, Role: {userRole}");

//                // Fetch all tickets based on user role
//                //  var tickets = await _maintenanceService.GetTicketsAsync(userId, userRole);

//                // Fetch all tickets based on user role
//                List<MaintenanceTicket> tickets;
//                try
//                {
//                    tickets = await _maintenanceService.GetTicketsAsync(userId, userRole);
//                    _logger.LogInformation($"Fetched {tickets.Count} tickets");
//                }
//                catch (Exception ex)
//                {
//                    _logger.LogError(ex, "Error fetching tickets from MaintenanceService");
//                    tickets = new List<MaintenanceTicket>();
//                }

//                // Apply filters if provided
//                if (!string.IsNullOrEmpty(category))
//                    tickets = tickets.Where(t => t.Category == category).ToList();

//                if (!string.IsNullOrEmpty(status))
//                    tickets = tickets.Where(t => t.Status == status).ToList();

//                if (!string.IsNullOrEmpty(urgency))
//                    tickets = tickets.Where(t => t.Urgency == urgency).ToList();

//                if (!string.IsNullOrEmpty(propertyId))
//                    tickets = tickets.Where(t => t.PropertyId == propertyId).ToList();

//                // Build dashboard ViewModel with statistics
//                var model = new MaintenanceDashboardViewModel
//                {
//                    Tickets = tickets,
//                    TotalRequests = tickets.Count,
//                    ActiveRequests = tickets.Count(t => t.Status == "In Progress" || t.Status == "Pending"),
//                    ResolvedRequests = tickets.Count(t => t.Status == "Resolved"),
//                    HighPriorityRequests = tickets.Count(t => t.Urgency == "High" || t.Urgency == "Emergency")
//                };

//                // Populate property dropdown for filtering
//                try
//                {
//                    var properties = await _propertyService.GetAllPropertiesAsync();
//                    _logger.LogInformation($"Fetched {properties.Count} properties");
//                    ViewBag.Properties = new SelectList(properties, "Id", "PropertyName");
//                }
//                catch (Exception ex)
//                {
//                    _logger.LogError(ex, "Error fetching properties from PropertyService");
//                    ViewBag.Properties = new SelectList(new List<Property>(), "Id", "PropertyName");
//                }

//                return View(model);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Critical error in maintenance dashboard");
//                TempData["AlertMessage"] = $"Error loading maintenance dashboard: {ex.Message}";
//                TempData["AlertType"] = "danger";

//                // Return empty model to prevent view crash
//                return View(new MaintenanceDashboardViewModel
//                {
//                    Tickets = new List<MaintenanceTicket>()
//                });
//            }
//        }

//        // GET: Maintenance/Create - Show form
//        public async Task<IActionResult> Create()
//        {
//            try
//            {
//                // Fetch all properties for dropdown
//                var properties = await _propertyService.GetAllPropertiesAsync();

//                // Create ViewModel with properties list
//                var model = new CreateTicketViewModel
//                {
//                    Properties = properties.Select(p => new SelectListItem
//                    {
//                        Value = p.Id,
//                        Text = p.PropertyName
//                    }).ToList()
//                };

//                return View(model);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error loading create maintenance form");
//                TempData["AlertMessage"] = "Error loading form. Please try again.";
//                TempData["AlertType"] = "danger";
//                return RedirectToAction(nameof(Index));
//            }
//        }

//        // POST: Maintenance/Create - Process form submission
//        [HttpPost]
//        [ValidateAntiForgeryToken]
//        public async Task<IActionResult> Create(CreateTicketViewModel model)
//        {
//            // If validation fails, reload form with existing data
//            if (!ModelState.IsValid)
//            {
//                try
//                {
//                    var properties = await _propertyService.GetAllPropertiesAsync();
//                    model.Properties = properties.Select(p => new SelectListItem
//                    {
//                        Value = p.Id,
//                        Text = p.PropertyName
//                    }).ToList();
//                }
//                catch (Exception ex)
//                {
//                    _logger.LogError(ex, "Error reloading properties after validation failure");
//                }

//                return View(model);
//            }

//            try
//            {
//                // Get property details using PropertyService
//                var property = await _propertyService.GetPropertyByIdAsync(model.PropertyId);

//                // Get unit details using PropertyService
//                var units = await _propertyService.GetUnitsByPropertyIdAsync(model.PropertyId);
//                var unit = units.FirstOrDefault(u => u.Id == model.UnitId);

//                // Convert ViewModel to domain model
//                var ticket = new MaintenanceTicket
//                {
//                    // Property & Unit Info
//                    PropertyId = model.PropertyId,
//                    PropertyName = property?.PropertyName ?? "Unknown Property",
//                    UnitId = model.UnitId,
//                    UnitNumber = unit?.UnitNumber ?? "Unknown Unit",

//                    // Issue Details
//                    Category = model.Category,
//                    Urgency = model.Urgency,
//                    Title = model.IssueTitle,
//                    Description = model.Description,
//                    ContactNumber = model.ContactNumber,
//                    EmergencyAccess = model.EmergencyAccess,

//                    // User Info (replace with actual authenticated user)
//                    TenantId = User.Identity?.Name ?? "guest_user",
//                    TenantName = User.Identity?.Name ?? "Guest User",

//                    // Status & Timestamps
//                    Status = "Pending",
//                    ReportedDate = DateTime.UtcNow,

//                    // Initialize collections
//                    PhotoUrls = new List<string>(),
//                    History = new List<TicketHistory>()
//                };

//                // Handle photo uploads if provided
//                if (model.IssuePhotos != null && model.IssuePhotos.Any())
//                {
//                    ticket.PhotoUrls = await UploadPhotosAsync(model.IssuePhotos);
//                }

//                // Add initial history entry
//                ticket.History.Add(new TicketHistory
//                {
//                    Action = "Ticket Created",
//                    Description = $"Maintenance request submitted for {ticket.Category} issue",
//                    Timestamp = DateTime.UtcNow,
//                    PerformedBy = ticket.TenantName
//                });

//                // Save to Firestore using MaintenanceService
//                var ticketId = await _maintenanceService.CreateTicketAsync(ticket);

//                // Set success message
//                TempData["AlertMessage"] = $"Maintenance request submitted successfully! Ticket ID: #{ticketId.Substring(0, 8)}";
//                TempData["AlertType"] = "success";

//                return RedirectToAction(nameof(Index));
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error creating maintenance ticket");

//                TempData["AlertMessage"] = "Error submitting maintenance request. Please try again.";
//                TempData["AlertType"] = "danger";

//                // Reload form
//                try
//                {
//                    var properties = await _propertyService.GetAllPropertiesAsync();
//                    model.Properties = properties.Select(p => new SelectListItem
//                    {
//                        Value = p.Id,
//                        Text = p.PropertyName
//                    }).ToList();
//                }
//                catch (Exception loadEx)
//                {
//                    _logger.LogError(loadEx, "Error reloading properties after create failure");
//                }

//                return View(model);
//            }
//        }

//        // GET: Maintenance/Details/id - View single ticket
//        public async Task<IActionResult> Details(string id)
//        {
//            if (string.IsNullOrEmpty(id))
//            {
//                TempData["AlertMessage"] = "Invalid ticket ID.";
//                TempData["AlertType"] = "warning";
//                return RedirectToAction(nameof(Index));
//            }

//            try
//            {
//                var ticket = await _maintenanceService.GetTicketByIdAsync(id);

//                if (ticket == null)
//                {
//                    TempData["AlertMessage"] = "Maintenance ticket not found.";
//                    TempData["AlertType"] = "warning";
//                    return RedirectToAction(nameof(Index));
//                }

//                return View(ticket);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error loading ticket details for {id}");
//                TempData["AlertMessage"] = "Error loading ticket details. Please try again.";
//                TempData["AlertType"] = "danger";
//                return RedirectToAction(nameof(Index));
//            }
//        }

//        // GET: Maintenance/MyTasks - Caretaker's assigned tasks
//        public async Task<IActionResult> MyTasks(string? status, string? urgency)
//        {
//            try
//            {
//                // Get current caretaker's ID (replace with actual authentication)
//                var userId = User.Identity?.Name ?? "caretaker_demo";

//                // Fetch tickets assigned to this caretaker
//                var tickets = await _maintenanceService.GetTicketsAsync(userId, "Caretaker");

//                // Apply filters
//                if (!string.IsNullOrEmpty(status))
//                    tickets = tickets.Where(t => t.Status == status).ToList();

//                if (!string.IsNullOrEmpty(urgency))
//                    tickets = tickets.Where(t => t.Urgency == urgency).ToList();

//                return View(tickets);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error loading caretaker tasks");
//                TempData["AlertMessage"] = "Error loading your tasks. Please try again.";
//                TempData["AlertType"] = "danger";
//                return View(new List<MaintenanceTicket>());
//            }
//        }

//        // POST: AJAX endpoint to update ticket status
//        [HttpPost]
//        public async Task<IActionResult> UpdateStatus(string id, string status)
//        {
//            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(status))
//            {
//                return BadRequest(new { success = false, message = "Invalid parameters" });
//            }

//            try
//            {
//                var userName = User.Identity?.Name ?? "System User";
//                await _maintenanceService.UpdateStatusAsync(id, status, "user_id", userName);

//                return Ok(new { success = true, message = $"Status updated to {status}" });
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error updating status for ticket {id}");
//                return StatusCode(500, new { success = false, message = "Error updating status. Please try again." });
//            }
//        }

//        // GET: AJAX endpoint to fetch units by property ID
//        [HttpGet]
//        public async Task<JsonResult> GetUnits(string propertyId)
//        {
//            try
//            {
//                if (string.IsNullOrEmpty(propertyId))
//                {
//                    return Json(new List<object>());
//                }

//                // Fetch units using PropertyService
//                var units = await _propertyService.GetUnitsByPropertyIdAsync(propertyId);

//                // Return simplified unit data for dropdown
//                var unitList = units.Select(u => new
//                {
//                    id = u.Id,
//                    number = u.UnitNumber,
//                    status = u.Status
//                }).ToList();

//                return Json(unitList);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, $"Error fetching units for property {propertyId}");
//                return Json(new List<object>());
//            }
//        }

//        // Helper method to upload photos to server
//        private async Task<List<string>> UploadPhotosAsync(List<IFormFile> files)
//        {
//            var uploadedPaths = new List<string>();
//            var uploadFolder = Path.Combine(_environment.WebRootPath, "uploads", "maintenance");

//            try
//            {
//                // Create directory if it doesn't exist
//                Directory.CreateDirectory(uploadFolder);

//                foreach (var file in files)
//                {
//                    if (file != null && file.Length > 0)
//                    {
//                        // Generate unique filename
//                        var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
//                        var filePath = Path.Combine(uploadFolder, uniqueFileName);

//                        // Save file to disk
//                        using (var stream = new FileStream(filePath, FileMode.Create))
//                        {
//                            await file.CopyToAsync(stream);
//                        }

//                        // Store relative path for web access
//                        uploadedPaths.Add($"/uploads/maintenance/{uniqueFileName}");
//                    }
//                }
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "Error uploading maintenance photos");
//            }

//            return uploadedPaths;
//        }
//    }
//}