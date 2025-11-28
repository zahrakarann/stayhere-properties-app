using Google.Cloud.Firestore;
using System.ComponentModel.DataAnnotations;

namespace StayHereProperties.Models
{
    [FirestoreData]
    public class MaintenanceTicket
    {
        [FirestoreDocumentId]
        public string? Id { get; set; }

        // --- Location Info ---
        [FirestoreProperty]
        [Required]
        public string PropertyId { get; set; }

        [FirestoreProperty]
        public string PropertyName { get; set; } // Stored for easier display

        [FirestoreProperty]
        [Required]
        public string UnitId { get; set; }

        [FirestoreProperty]
        public string UnitNumber { get; set; } // Stored for easier display

        // --- Request Details ---
        [FirestoreProperty]
        [Required]
        public string Category { get; set; } // Plumbing, Electrical, etc.

        [FirestoreProperty]
        [Required]
        public string Urgency { get; set; } // Low, Medium, High, Emergency

        [FirestoreProperty]
        [Required]
        public string Title { get; set; }

        [FirestoreProperty]
        [Required]
        public string Description { get; set; }

        [FirestoreProperty]
        public List<string> PhotoUrls { get; set; } = new List<string>();

        [FirestoreProperty]
        public bool EmergencyAccess { get; set; }

        // --- People ---
        [FirestoreProperty]
        public string TenantId { get; set; } // Who reported it

        [FirestoreProperty]
        public string TenantName { get; set; }

        [FirestoreProperty]
        public string ContactNumber { get; set; }

        [FirestoreProperty]
        public string? AssignedToId { get; set; } // The Caretaker's ID

        [FirestoreProperty]
        public string? AssignedToName { get; set; }

        // --- Status & Time ---
        [FirestoreProperty]
        public string Status { get; set; } = "Pending"; // Pending, In Progress, Resolved, Closed

        [FirestoreProperty]
        public DateTime ReportedDate { get; set; } = DateTime.UtcNow;

        [FirestoreProperty]
        public DateTime? ResolvedDate { get; set; }

        [FirestoreProperty]
        public List<TicketHistory> History { get; set; } = new List<TicketHistory>();
    }

    [FirestoreData]
    public class TicketHistory
    {
        [FirestoreProperty]
        public string Action { get; set; } // e.g., "Created", "Status Change", "Note"

        [FirestoreProperty]
        public string Description { get; set; }

        [FirestoreProperty]
        public DateTime Timestamp { get; set; }

        [FirestoreProperty]
        public string PerformedBy { get; set; }
    }
}