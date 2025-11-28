using Google.Cloud.Firestore;
using System.ComponentModel.DataAnnotations;

namespace StayHereProperties.Models
{
    [FirestoreData]
    public class Unit
    {
        [FirestoreDocumentId]
        public string? Id { get; set; }

        [FirestoreProperty]
        [Required(ErrorMessage = "Property ID is required")]
        public string PropertyId { get; set; } = string.Empty;

        [FirestoreProperty]
        public string PropertyName { get; set; } = string.Empty;

        [FirestoreProperty]
        [Required(ErrorMessage = "Unit number is required")]
        public string UnitNumber { get; set; } = string.Empty;

        [FirestoreProperty]
        [Range(0, double.MaxValue, ErrorMessage = "Rent must be 0 or greater")]
        public double Rent { get; set; }

        [FirestoreProperty]
        public string Status { get; set; } = "Vacant"; // Vacant or Occupied

        [FirestoreProperty]
        public string? CurrentTenantId { get; set; }

        [FirestoreProperty]
        public string? CurrentTenantName { get; set; }

        [FirestoreProperty]
        public string? LeaseId { get; set; }

        [FirestoreProperty]
        public DateTime? LeaseEndDate { get; set; }

        [FirestoreProperty]
        public DateTime CreatedAt { get; set; }

        [FirestoreProperty]
        public DateTime UpdatedAt { get; set; }
    }
}