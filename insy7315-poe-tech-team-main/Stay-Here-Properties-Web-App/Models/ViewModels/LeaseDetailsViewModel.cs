namespace StayHereProperties.Models.ViewModels
{
    public class LeaseDetailsViewModel
    {
        public Lease? Lease { get; set; }
        public List<Payment> Payments { get; set; } = new();
        public double TotalPaid { get; set; }
        public double OutstandingBalance { get; set; }
    }
}

