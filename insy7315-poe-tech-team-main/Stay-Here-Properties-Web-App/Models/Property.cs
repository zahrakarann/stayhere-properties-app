using Google.Cloud.Firestore;
using System.ComponentModel.DataAnnotations;

namespace StayHereProperties.Models
{
    [FirestoreData]
    public class Property
    {
        [FirestoreDocumentId]
        public string? Id { get; set; }

        [FirestoreProperty]
        [Required(ErrorMessage = "Property name is required")]
        public string PropertyName { get; set; } = string.Empty;

        [FirestoreProperty]
        [Required(ErrorMessage = "Address is required")]
        public string Address { get; set; } = string.Empty;

        [FirestoreProperty]
        [Required(ErrorMessage = "City is required")]
        public string City { get; set; } = string.Empty;

        [FirestoreProperty]
        public string? PostalCode { get; set; }

        [FirestoreProperty]
        [Required(ErrorMessage = "Number of units is required")]
        [Range(1, int.MaxValue, ErrorMessage = "Number of units must be at least 1")]
        public int NumberOfUnits { get; set; }

        [FirestoreProperty]
        public int OccupiedUnits { get; set; } = 0;

        [FirestoreProperty]
        [Required(ErrorMessage = "Monthly rent is required")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Monthly rent must be greater than 0")]
        public double MonthlyRent { get; set; }

        [FirestoreProperty]
        [Required(ErrorMessage = "Property type is required")]
        public string PropertyType { get; set; } = string.Empty;

        [FirestoreProperty]
        public int Bedrooms { get; set; }

        [FirestoreProperty]
        public int Bathrooms { get; set; }

        [FirestoreProperty]
        public int Parking { get; set; }

        [FirestoreProperty]
        public string? Description { get; set; }

        [FirestoreProperty]
        public List<string> PropertyImages { get; set; } = new List<string>();

        [FirestoreProperty]
        public string? OwnerId { get; set; }

        [FirestoreProperty]
        public string Status { get; set; } = "Active";

        [FirestoreProperty]
        public DateTime AcquisitionDate { get; set; }

        [FirestoreProperty]
        public DateTime CreatedAt { get; set; }

        [FirestoreProperty]
        public DateTime UpdatedAt { get; set; }

        // Calculated properties (not stored in Firestore)
        public double OccupancyRate => NumberOfUnits > 0
            ? Math.Round((double)OccupiedUnits / NumberOfUnits * 100, 1)
            : 0;

        public double TotalMonthlyRevenue => MonthlyRent * OccupiedUnits;

        public double AverageRentPerUnit => NumberOfUnits > 0
            ? Math.Round(MonthlyRent / NumberOfUnits, 2)
            : 0;
    }
}
