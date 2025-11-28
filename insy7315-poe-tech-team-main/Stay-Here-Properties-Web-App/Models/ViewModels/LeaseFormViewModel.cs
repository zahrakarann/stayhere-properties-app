using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace StayHereProperties.Models.ViewModels
{
    public class LeaseFormViewModel
    {
        [Required]
        [Display(Name = "Tenant Name")]
        public string TenantName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "Tenant Email")]
        public string TenantEmail { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Tenant Phone")]
        public string TenantPhone { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Property")]
        public string PropertyName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Unit")]
        public string UnitNumber { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Lease Start Date")]
        public DateTime StartDate { get; set; } = DateTime.Today;

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Lease End Date")]
        public DateTime EndDate { get; set; } = DateTime.Today.AddYears(1);

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Monthly rent must be greater than zero")]
        [Display(Name = "Monthly Rent (R)")]
        public double MonthlyRent { get; set; }

        [Required]
        [Range(0.0, double.MaxValue)]
        [Display(Name = "Security Deposit (R)")]
        public double SecurityDeposit { get; set; }

        [Required]
        [Display(Name = "Payment Due Day")]
        public int PaymentDueDay { get; set; } = 1;

        [Required]
        [Display(Name = "Lease Type")]
        public string LeaseType { get; set; } = "fixed";

        [Display(Name = "Terms & Conditions")]
        public string? Terms { get; set; }

        [Display(Name = "Additional Notes")]
        public string? Notes { get; set; }

        [Display(Name = "Email lease agreement to tenant")]
        public bool EmailAgreement { get; set; } = true;

        public IEnumerable<SelectListItem> PaymentDueOptions { get; set; } = Enumerable.Empty<SelectListItem>();
        public IEnumerable<SelectListItem> LeaseTypeOptions { get; set; } = Enumerable.Empty<SelectListItem>();
        public IEnumerable<SelectListItem> PropertyOptions { get; set; } = Enumerable.Empty<SelectListItem>();
    }
}

