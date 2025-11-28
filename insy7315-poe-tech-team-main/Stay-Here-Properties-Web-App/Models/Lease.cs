using Google.Cloud.Firestore;
using System.ComponentModel.DataAnnotations;

namespace StayHereProperties.Models
{
    [FirestoreData]
    public class Lease
    {
        [FirestoreDocumentId]
        public string? Id { get; set; }

        [FirestoreProperty]
        public string TenantName { get; set; } = string.Empty;

        [FirestoreProperty]
        public string TenantEmail { get; set; } = string.Empty;

        [FirestoreProperty]
        public string TenantPhone { get; set; } = string.Empty;

        [FirestoreProperty]
        public string PropertyName { get; set; } = string.Empty;

        [FirestoreProperty]
        public string UnitNumber { get; set; } = string.Empty;

        [FirestoreProperty]
        public DateTime StartDate { get; set; }

        [FirestoreProperty]
        public DateTime EndDate { get; set; }

        [FirestoreProperty]
        public double MonthlyRent { get; set; }

        [FirestoreProperty]
        public double SecurityDeposit { get; set; }

        [FirestoreProperty]
        public int PaymentDueDay { get; set; } = 1;

        [FirestoreProperty]
        public string LeaseType { get; set; } = "fixed";

        [FirestoreProperty]
        public string Status { get; set; } = "Active";

        [FirestoreProperty]
        public string UnitStatus { get; set; } = "Occupied";

        [FirestoreProperty]
        public string? Terms { get; set; }

        [FirestoreProperty]
        public string? Notes { get; set; }

        [FirestoreProperty]
        public bool EmailAgreement { get; set; } = true;

        [FirestoreProperty]
        public DateTime CreatedAt { get; set; }

        [FirestoreProperty]
        public DateTime UpdatedAt { get; set; }
    }
}

