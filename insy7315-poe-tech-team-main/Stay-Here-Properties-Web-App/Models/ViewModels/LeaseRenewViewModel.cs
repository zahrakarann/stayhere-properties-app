using System.ComponentModel.DataAnnotations;

namespace StayHereProperties.Models.ViewModels
{
    public class LeaseRenewViewModel
    {
        [Required]
        public string Id { get; set; } = string.Empty;

        public string TenantName { get; set; } = string.Empty;
        public string PropertyName { get; set; } = string.Empty;
        public string UnitNumber { get; set; } = string.Empty;
        public DateTime CurrentStartDate { get; set; }
        public DateTime CurrentEndDate { get; set; }
        public double CurrentRent { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "New Start Date")]
        public DateTime NewStartDate { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "New End Date")]
        public DateTime NewEndDate { get; set; }

        [Required]
        [Range(0.01, double.MaxValue)]
        [Display(Name = "New Monthly Rent (R)")]
        public double MonthlyRent { get; set; }

        [Required]
        [Display(Name = "Lease Term")]
        public string LeaseType { get; set; } = "fixed";

        [Display(Name = "Renewal Notes")]
        public string? RenewalNotes { get; set; }

        [Display(Name = "Email renewal agreement to tenant")]
        public bool EmailAgreement { get; set; } = true;
    }
}

