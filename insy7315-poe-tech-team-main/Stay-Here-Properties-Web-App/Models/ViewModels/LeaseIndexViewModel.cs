namespace StayHereProperties.Models.ViewModels
{
    public class LeaseIndexViewModel
    {
        public List<Lease> Leases { get; set; } = new();
        public int ActiveCount { get; set; }
        public int ExpiringSoonCount { get; set; }
        public double MonthlyRevenue { get; set; }
        public double OccupancyRate { get; set; }
        public int TotalUnits { get; set; }
        public int OccupiedUnits { get; set; }
        public string? StatusFilter { get; set; }
    }
}

