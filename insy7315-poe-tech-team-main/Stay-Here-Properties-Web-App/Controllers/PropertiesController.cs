using Microsoft.AspNetCore.Mvc;
using StayHereProperties.Models;
using StayHereProperties.Services;

namespace StayHereProperties.Controllers
{
    public class PropertiesController : Controller
    {
        private readonly PropertyService _propertyService;
        private readonly ILogger<PropertiesController> _logger;
        private readonly IWebHostEnvironment _environment;

        public PropertiesController(PropertyService propertyService, ILogger<PropertiesController> logger, IWebHostEnvironment environment)
        {
            _propertyService = propertyService;
            _logger = logger;
            _environment = environment;
        }

        // GET: Properties/Index
        public async Task<IActionResult> Index()
        {
            var properties = await _propertyService.GetAllPropertiesAsync();
            var stats = await _propertyService.GetPropertyStatisticsAsync();

            ViewBag.TotalProperties = stats.TotalProperties;
            ViewBag.OccupancyRate = stats.OccupancyRate;
            ViewBag.MonthlyRevenue = stats.MonthlyRevenue;
            ViewBag.VacantUnits = stats.VacantUnits;

            return View(properties);
        }

        // GET: Properties/Create
        [HttpGet]
        public IActionResult Create()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(userRole) && !User.Identity.IsAuthenticated)
            {
                TempData["AlertMessage"] = "Please log in to add properties.";
                TempData["AlertType"] = "warning";
                return RedirectToAction("Index");
            }
            return View();
        }

        // POST: Properties/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Property property, List<IFormFile>? PropertyImages)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["AlertMessage"] = "Please fill in all required fields correctly.";
                    TempData["AlertType"] = "danger";
                    return View(property);
                }

                // Handle file uploads
                if (PropertyImages != null && PropertyImages.Any())
                {
                    var imagePaths = await UploadImagesAsync(PropertyImages);
                    property.PropertyImages = imagePaths;
                }

                var propertyId = await _propertyService.CreatePropertyAsync(property);

                if (propertyId != null)
                {
                    TempData["AlertMessage"] = "Property added successfully!";
                    TempData["AlertType"] = "success";
                    return RedirectToAction(nameof(Details), new { id = propertyId });
                }
                else
                {
                    TempData["AlertMessage"] = "Error adding property. Please try again.";
                    TempData["AlertType"] = "danger";
                    return View(property);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating property");
                TempData["AlertMessage"] = "Error adding property. Please try again.";
                TempData["AlertType"] = "danger";
                return View(property);
            }
        }

        // GET: Properties/Details/id
        public async Task<IActionResult> Details(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                TempData["AlertMessage"] = "Property not specified.";
                TempData["AlertType"] = "warning";
                return RedirectToAction(nameof(Index));
            }

            var property = await _propertyService.GetPropertyByIdAsync(id);
            if (property == null)
            {
                TempData["AlertMessage"] = "Property not found.";
                TempData["AlertType"] = "danger";
                return RedirectToAction(nameof(Index));
            }

            // Get units for this property
            var units = await _propertyService.GetUnitsByPropertyIdAsync(id);
            ViewBag.Units = units;

            return View(property);
        }

        // GET: Properties/Edit/id
        [HttpGet]
        public async Task<IActionResult> Edit(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                TempData["AlertMessage"] = "Property not specified.";
                TempData["AlertType"] = "warning";
                return RedirectToAction(nameof(Index));
            }

            var property = await _propertyService.GetPropertyByIdAsync(id);
            if (property == null)
            {
                TempData["AlertMessage"] = "Property not found.";
                TempData["AlertType"] = "danger";
                return RedirectToAction(nameof(Index));
            }

            return View(property);
        }

        // POST: Properties/Edit/id
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, Property property, List<IFormFile>? PropertyImages)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["AlertMessage"] = "Please fill in all required fields correctly.";
                    TempData["AlertType"] = "danger";
                    return View(property);
                }

                // Handle new file uploads
                if (PropertyImages != null && PropertyImages.Any())
                {
                    var imagePaths = await UploadImagesAsync(PropertyImages);
                    property.PropertyImages.AddRange(imagePaths);
                }

                var success = await _propertyService.UpdatePropertyAsync(id, property);

                if (success)
                {
                    TempData["AlertMessage"] = "Property updated successfully!";
                    TempData["AlertType"] = "success";
                    return RedirectToAction(nameof(Details), new { id });
                }
                else
                {
                    TempData["AlertMessage"] = "Error updating property. Please try again.";
                    TempData["AlertType"] = "danger";
                    return View(property);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating property");
                TempData["AlertMessage"] = "Error updating property. Please try again.";
                TempData["AlertType"] = "danger";
                return View(property);
            }
        }

        // POST: Properties/Delete/id
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                var success = await _propertyService.DeletePropertyAsync(id);

                if (success)
                {
                    TempData["AlertMessage"] = "Property deleted successfully!";
                    TempData["AlertType"] = "success";
                }
                else
                {
                    TempData["AlertMessage"] = "Error deleting property.";
                    TempData["AlertType"] = "danger";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting property");
                TempData["AlertMessage"] = "Error deleting property.";
                TempData["AlertType"] = "danger";
            }

            return RedirectToAction(nameof(Index));
        }

        // Helper method to upload images
        private async Task<List<string>> UploadImagesAsync(List<IFormFile> files)
        {
            var imagePaths = new List<string>();
            var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "properties");

            // Create directory if it doesn't exist
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            foreach (var file in files)
            {
                if (file.Length > 0)
                {
                    var uniqueFileName = $"{Guid.NewGuid()}_{file.FileName}";
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(fileStream);
                    }

                    imagePaths.Add($"/uploads/properties/{uniqueFileName}");
                }
            }

            return imagePaths;
        }
    }
}