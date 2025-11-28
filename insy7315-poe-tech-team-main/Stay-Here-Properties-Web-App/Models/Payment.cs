using Google.Cloud.Firestore;

namespace StayHereProperties.Models
{
    [FirestoreData]
    public class Payment
    {
        [FirestoreDocumentId]
        public string? Id { get; set; }

        [FirestoreProperty]
        public string LeaseId { get; set; } = string.Empty;

        [FirestoreProperty]
        public DateTime PaymentDate { get; set; }

        [FirestoreProperty]
        public double Amount { get; set; }

        [FirestoreProperty]
        public string Method { get; set; } = string.Empty;

        [FirestoreProperty]
        public string Status { get; set; } = "Paid";

        [FirestoreProperty]
        public string Reference { get; set; } = string.Empty;

        [FirestoreProperty]
        public string? Notes { get; set; }

        [FirestoreProperty]
        public DateTime CreatedAt { get; set; }
    }
}

