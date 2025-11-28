using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace StayHereProperties.Models
{
    public class CreateTicketViewModel
    {
        [Required(ErrorMessage = "Please select a property")]
        public string PropertyId { get; set; }

        [Required(ErrorMessage = "Please select a unit")]
        public string UnitId { get; set; }

        [Required]
        public string Category { get; set; }

        [Required]
        public string Urgency { get; set; }

        [Required]
        public string IssueTitle { get; set; }

        [Required]
        public string Description { get; set; }

        [Required]
        public string ContactNumber { get; set; }

        public bool EmergencyAccess { get; set; }

        public List<IFormFile>? IssuePhotos { get; set; }

        // Dropdown Data
        public IEnumerable<SelectListItem>? Properties { get; set; }
    }

    public class MaintenanceDashboardViewModel
    {
        public List<MaintenanceTicket> Tickets { get; set; } = new List<MaintenanceTicket>();
        public int TotalRequests { get; set; }
        public int ActiveRequests { get; set; }
        public int ResolvedRequests { get; set; }
        public int HighPriorityRequests { get; set; }
    }
}