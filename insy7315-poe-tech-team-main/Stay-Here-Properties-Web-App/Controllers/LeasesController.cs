using Google.Cloud.Firestore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using StayHereProperties.Models;
using StayHereProperties.Models.ViewModels;
using StayHereProperties.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace StayHereProperties.Controllers
{
    public class LeasesController : Controller
    {
            private readonly FirestoreDb _firestoreDb;
            private readonly ILogger<LeasesController> _logger;

            private static readonly Dictionary<string, string[]> PropertyUnits = new()
            {
                ["Blue Hills Estate"] = new[] { "Unit A", "Unit B", "Unit C", "Unit D" },
                ["Birchleigh Apartments"] = new[] { "Unit 1", "Unit 2", "Unit 3" },
                ["Florida Complex"] = new[] { "Unit 4", "Unit 5", "Unit 6" }
            };

            private static readonly (int Value, string Label)[] PaymentDays =
            {
            (1, "1st"),
            (5, "5th"),
            (10, "10th"),
            (15, "15th"),
            (20, "20th"),
            (25, "25th")
        };

            private static readonly Dictionary<string, string> LeaseTypeLabels = new()
            {
                ["fixed"] = "Fixed Term (12 months)",
                ["monthly"] = "Month-to-Month",
                ["6months"] = "6 Months",
                ["24months"] = "24 Months"
            };

            public LeasesController(FirebaseService firebaseService, ILogger<LeasesController> logger)
            {
                _firestoreDb = firebaseService.GetDb();
                _logger = logger;
            }

            public async Task<IActionResult> Index(string? status)
            {
                await EnsureSeedDataAsync();
                await RefreshLeaseStatusesAsync();

                var leases = await GetAllLeasesAsync();

                if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
                {
                    leases = leases
                        .Where(l => l.Status.Equals(status, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                var (occupied, totalUnits) = await GetUnitStatsAsync();

                var viewModel = new LeaseIndexViewModel
                {
                    Leases = leases.OrderByDescending(l => l.StartDate).ToList(),
                    ActiveCount = leases.Count(l => l.Status == "Active"),
                    ExpiringSoonCount = leases.Count(l => l.Status == "Expiring Soon"),
                    MonthlyRevenue = Math.Round(leases.Where(l => l.Status != "Expired").Sum(l => l.MonthlyRent), 2),
                    TotalUnits = totalUnits,
                    OccupiedUnits = occupied,
                    OccupancyRate = totalUnits == 0 ? 0 : Math.Round((double)occupied / totalUnits * 100, 1),
                    StatusFilter = status
                };

                return View(viewModel);
            }

            [HttpGet]
            public IActionResult Create()
            {
                var model = new LeaseFormViewModel
                {
                    StartDate = DateTime.Today,
                    EndDate = DateTime.Today.AddYears(1),
                    PaymentDueDay = 1,
                    LeaseType = "fixed",
                    EmailAgreement = true
                };

                PopulateSelectLists(model);
                return View(model);
            }

            [HttpPost]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> Create(LeaseFormViewModel model)
            {
                PopulateSelectLists(model);

                if (model.EndDate <= model.StartDate)
                {
                    ModelState.AddModelError(nameof(model.EndDate), "End date must be later than the start date.");
                }

                if (model.MonthlyRent <= 0)
                {
                    ModelState.AddModelError(nameof(model.MonthlyRent), "Monthly rent must be greater than zero.");
                }

                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                if (await IsUnitOccupiedAsync(model.PropertyName, model.UnitNumber))
                {
                    ModelState.AddModelError(nameof(model.UnitNumber), "Selected unit is currently occupied. Choose another unit or renew its lease.");
                    return View(model);
                }

                var lease = new Lease
                {
                    TenantName = model.TenantName.Trim(),
                    TenantEmail = model.TenantEmail.Trim(),
                    TenantPhone = model.TenantPhone.Trim(),
                    PropertyName = model.PropertyName,
                    UnitNumber = model.UnitNumber,
                    StartDate = NormalizeDate(model.StartDate),
                    EndDate = NormalizeDate(model.EndDate),
                    MonthlyRent = Math.Round(model.MonthlyRent, 2),
                    SecurityDeposit = Math.Round(model.SecurityDeposit, 2),
                    PaymentDueDay = model.PaymentDueDay,
                    LeaseType = model.LeaseType,
                    Terms = model.Terms,
                    Notes = model.Notes,
                    EmailAgreement = model.EmailAgreement,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    UnitStatus = "Occupied"
                };

                lease.Status = CalculateLeaseStatus(lease);

                var docRef = await _firestoreDb.Collection("leases").AddAsync(lease);
                await UpdateUnitStatusAsync(lease.PropertyName, lease.UnitNumber, "Occupied", docRef.Id);

                TempData["AlertMessage"] = $"Lease created successfully for {lease.TenantName}.";
                TempData["AlertType"] = "success";

                return RedirectToAction(nameof(Details), new { id = docRef.Id });
            }

            [HttpGet]
            public async Task<IActionResult> Details(string? id)
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    TempData["AlertMessage"] = "Lease not specified.";
                    return RedirectToAction(nameof(Index));
                }

                var lease = await GetLeaseAsync(id);
                if (lease == null)
                {
                    return NotFound();
                }

                var payments = await GetPaymentsForLeaseAsync(id);
                var totalPaid = payments.Sum(p => p.Amount);
                var outstanding = CalculateOutstandingBalance(lease, payments);

                var viewModel = new LeaseDetailsViewModel
                {
                    Lease = lease,
                    Payments = payments.OrderByDescending(p => p.PaymentDate).ToList(),
                    TotalPaid = Math.Round(totalPaid, 2),
                    OutstandingBalance = Math.Max(0, Math.Round(outstanding, 2))
                };

                return View(viewModel);
            }

            [HttpGet]
            public async Task<IActionResult> Renew(string? id)
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    TempData["AlertMessage"] = "Lease not specified.";
                    return RedirectToAction(nameof(Index));
                }

                var lease = await GetLeaseAsync(id);
                if (lease == null)
                {
                    return NotFound();
                }

                var model = new LeaseRenewViewModel
                {
                    Id = lease.Id ?? id,
                    TenantName = lease.TenantName,
                    PropertyName = lease.PropertyName,
                    UnitNumber = lease.UnitNumber,
                    CurrentStartDate = lease.StartDate,
                    CurrentEndDate = lease.EndDate,
                    CurrentRent = lease.MonthlyRent,
                    NewStartDate = lease.EndDate.AddDays(1),
                    NewEndDate = lease.EndDate.AddYears(1),
                    MonthlyRent = lease.MonthlyRent,
                    LeaseType = lease.LeaseType,
                    EmailAgreement = true
                };

                return View(model);
            }

            [HttpPost]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> Renew(LeaseRenewViewModel model)
            {
                if (model.NewEndDate <= model.NewStartDate)
                {
                    ModelState.AddModelError(nameof(model.NewEndDate), "New end date must be after the new start date.");
                }

                if (model.MonthlyRent <= 0)
                {
                    ModelState.AddModelError(nameof(model.MonthlyRent), "Monthly rent must be greater than zero.");
                }

                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                var lease = await GetLeaseAsync(model.Id);
                if (lease == null)
                {
                    return NotFound();
                }

                lease.StartDate = NormalizeDate(model.NewStartDate);
                lease.EndDate = NormalizeDate(model.NewEndDate);
                lease.MonthlyRent = Math.Round(model.MonthlyRent, 2);
                lease.LeaseType = model.LeaseType;
                lease.Notes = model.RenewalNotes;
                lease.EmailAgreement = model.EmailAgreement;
                lease.Status = CalculateLeaseStatus(lease);
                lease.UnitStatus = "Occupied";
                lease.UpdatedAt = DateTime.UtcNow;

                var updateData = new Dictionary<string, object>
                {
                { nameof(Lease.StartDate), lease.StartDate },
                { nameof(Lease.EndDate), lease.EndDate },
                { nameof(Lease.MonthlyRent), lease.MonthlyRent },
                    { nameof(Lease.LeaseType), lease.LeaseType },
                { nameof(Lease.Notes), lease.Notes ?? string.Empty },
                { nameof(Lease.EmailAgreement), lease.EmailAgreement },
                { nameof(Lease.Status), lease.Status },
                { nameof(Lease.UnitStatus), lease.UnitStatus },
                { nameof(Lease.UpdatedAt), lease.UpdatedAt }
            };

                await _firestoreDb.Collection("leases").Document(model.Id).SetAsync(updateData, SetOptions.MergeAll);
                await UpdateUnitStatusAsync(lease.PropertyName, lease.UnitNumber, "Occupied", lease.Id ?? model.Id);

                TempData["AlertMessage"] = $"Lease #{model.Id} renewed successfully.";
                TempData["AlertType"] = "success";

                return RedirectToAction(nameof(Details), new { id = model.Id });
            }

            private void PopulateSelectLists(LeaseFormViewModel model)
            {
                model.PaymentDueOptions = PaymentDays
                    .Select(day => new SelectListItem($"{day.Label} of each month", day.Value.ToString(), day.Value == model.PaymentDueDay))
                    .ToList();

                model.LeaseTypeOptions = LeaseTypeLabels
                    .Select(type => new SelectListItem(type.Value, type.Key, type.Key == model.LeaseType))
                    .ToList();

                model.PropertyOptions = PropertyUnits.Keys
                    .Select(property => new SelectListItem(property, property, property.Equals(model.PropertyName, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
            }

            private async Task<List<Lease>> GetAllLeasesAsync()
            {
                var snapshot = await _firestoreDb.Collection("leases").GetSnapshotAsync();
                return snapshot.Documents
                    .Where(doc => doc.Exists)
                    .Select(doc =>
                    {
                        var lease = doc.ConvertTo<Lease>();
                        lease.Id ??= doc.Id;
                        lease.Status = CalculateLeaseStatus(lease);
                        return lease;
                    })
                    .ToList();
            }

            private async Task<Lease?> GetLeaseAsync(string id)
            {
                var snapshot = await _firestoreDb.Collection("leases").Document(id).GetSnapshotAsync();
                if (!snapshot.Exists)
                {
                    return null;
                }

                var lease = snapshot.ConvertTo<Lease>();
                lease.Id ??= snapshot.Id;
                lease.Status = CalculateLeaseStatus(lease);
                return lease;
            }

            private async Task<List<Payment>> GetPaymentsForLeaseAsync(string leaseId)
            {
                var snapshot = await _firestoreDb.Collection("payments")
                    .WhereEqualTo(nameof(Payment.LeaseId), leaseId)
                    .GetSnapshotAsync();

                return snapshot.Documents
                    .Where(doc => doc.Exists)
                    .Select(doc =>
                    {
                        var payment = doc.ConvertTo<Payment>();
                        payment.Id ??= doc.Id;
                        return payment;
                    })
                    .ToList();
            }

            private static string CalculateLeaseStatus(Lease lease)
            {
                var today = DateTime.Today;

                if (lease.EndDate < today)
                {
                    return "Expired";
                }

                if (lease.EndDate <= today.AddDays(30))
                {
                    return "Expiring Soon";
                }

                return "Active";
            }

            private static double CalculateOutstandingBalance(Lease lease, IEnumerable<Payment> payments)
            {
                var months = Math.Max(1, ((lease.EndDate.Year - lease.StartDate.Year) * 12) + lease.EndDate.Month - lease.StartDate.Month);
                var totalLeaseValue = months * lease.MonthlyRent;
                var paid = payments.Sum(p => p.Amount);
                return totalLeaseValue - paid;
            }

            private async Task<bool> IsUnitOccupiedAsync(string propertyName, string unitNumber)
            {
                var docId = BuildUnitDocId(propertyName, unitNumber);
                var doc = await _firestoreDb.Collection("units").Document(docId).GetSnapshotAsync();
                return doc.Exists && doc.ContainsField("Status") && doc.GetValue<string>("Status").Equals("Occupied", StringComparison.OrdinalIgnoreCase);
            }

            private async Task UpdateUnitStatusAsync(string propertyName, string unitNumber, string status, string? leaseId = null)
            {
                var docId = BuildUnitDocId(propertyName, unitNumber);
                var docRef = _firestoreDb.Collection("units").Document(docId);
                await docRef.SetAsync(new Dictionary<string, object>
            {
                { "PropertyName", propertyName },
                { "UnitNumber", unitNumber },
                { "Status", status },
                { "LeaseId", leaseId ?? string.Empty },
                { "UpdatedAt", Timestamp.FromDateTime(DateTime.UtcNow) }
            }, SetOptions.MergeAll);
            }

            private async Task<(int occupied, int total)> GetUnitStatsAsync()
            {
                var snapshot = await _firestoreDb.Collection("units").GetSnapshotAsync();
                if (snapshot.Count == 0)
                {
                    return (0, 0);
                }

                var occupied = snapshot.Documents.Count(doc =>
                    doc.ContainsField("Status") &&
                    doc.GetValue<string>("Status").Equals("Occupied", StringComparison.OrdinalIgnoreCase));

                return (occupied, snapshot.Count);
            }

            private static string BuildUnitDocId(string propertyName, string unitNumber)
            {
                var normalizedProperty = propertyName.Replace(" ", "_").ToLowerInvariant();
                var normalizedUnit = unitNumber.Replace(" ", "_").ToLowerInvariant();
                return $"{normalizedProperty}_{normalizedUnit}";
            }

            private async Task EnsureSeedDataAsync()
            {
                var leasesSnapshot = await _firestoreDb.Collection("leases").Limit(1).GetSnapshotAsync();
                if (leasesSnapshot.Count == 0)
                {
                    await SeedSampleDataAsync();
                }

                var unitSnapshot = await _firestoreDb.Collection("units").GetSnapshotAsync();
                var expectedUnits = PropertyUnits.Sum(p => p.Value.Length);
                if (unitSnapshot.Count < expectedUnits)
                {
                    var batch = _firestoreDb.StartBatch();
                    var existing = unitSnapshot.Documents.Select(d => d.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

                    foreach (var property in PropertyUnits)
                    {
                        foreach (var unit in property.Value)
                        {
                            var docId = BuildUnitDocId(property.Key, unit);
                            if (existing.Contains(docId))
                            {
                                continue;
                            }

                            var docRef = _firestoreDb.Collection("units").Document(docId);
                            batch.Set(docRef, new Dictionary<string, object>
                        {
                            { "PropertyName", property.Key },
                            { "UnitNumber", unit },
                            { "Status", "Vacant" },
                            { "LeaseId", string.Empty },
                            { "UpdatedAt", Timestamp.FromDateTime(DateTime.UtcNow) }
                        }, SetOptions.MergeAll);
                        }
                    }

                    await batch.CommitAsync();
                }
            }

            private async Task SeedSampleDataAsync()
            {
                var sampleLeases = new List<Lease>
            {
                new()
                {
                    TenantName = "John Doe",
                    TenantEmail = "john.doe@email.com",
                    TenantPhone = "+27 83 123 4567",
                    PropertyName = "Blue Hills Estate",
                    UnitNumber = "Unit B",
                    StartDate = NormalizeDate(DateTime.Today.AddMonths(-9)),
                    EndDate = NormalizeDate(DateTime.Today.AddMonths(3)),
                    MonthlyRent = 5000,
                    SecurityDeposit = 5000,
                    PaymentDueDay = 1,
                    LeaseType = "fixed",
                    Terms = "Standard 12 month agreement.",
                    Notes = "Prefers email communication.",
                    EmailAgreement = true,
                    CreatedAt = DateTime.UtcNow.AddMonths(-9),
                    UpdatedAt = DateTime.UtcNow.AddMonths(-1),
                    UnitStatus = "Occupied"
                },
                new()
                {
                    TenantName = "Sarah Wilson",
                    TenantEmail = "sarah.wilson@email.com",
                    TenantPhone = "+27 82 987 6543",
                    PropertyName = "Birchleigh Apartments",
                    UnitNumber = "Unit 2",
                    StartDate = NormalizeDate(DateTime.Today.AddMonths(-7)),
                    EndDate = NormalizeDate(DateTime.Today.AddMonths(5)),
                    MonthlyRent = 4200,
                    SecurityDeposit = 4200,
                    PaymentDueDay = 5,
                    LeaseType = "fixed",
                    Terms = "Standard 12 month agreement.",
                    Notes = "Paid ahead for first 2 months.",
                    EmailAgreement = true,
                    CreatedAt = DateTime.UtcNow.AddMonths(-7),
                    UpdatedAt = DateTime.UtcNow.AddDays(-10),
                    UnitStatus = "Occupied"
                },
                new()
                {
                    TenantName = "Mike Johnson",
                    TenantEmail = "mike.johnson@email.com",
                    TenantPhone = "+27 81 555 1234",
                    PropertyName = "Florida Complex",
                    UnitNumber = "Unit 4",
                    StartDate = NormalizeDate(DateTime.Today.AddMonths(-11)),
                    EndDate = NormalizeDate(DateTime.Today.AddMonths(1)),
                    MonthlyRent = 2000,
                    SecurityDeposit = 2000,
                    PaymentDueDay = 10,
                    LeaseType = "6months",
                    Terms = "Short term lease agreement.",
                    Notes = "Requested renewal reminder.",
                    EmailAgreement = true,
                    CreatedAt = DateTime.UtcNow.AddMonths(-11),
                    UpdatedAt = DateTime.UtcNow.AddDays(-5),
                    UnitStatus = "Occupied"
                }
            };

                foreach (var lease in sampleLeases)
                {
                    lease.Status = CalculateLeaseStatus(lease);
                    var docRef = await _firestoreDb.Collection("leases").AddAsync(lease);
                    await UpdateUnitStatusAsync(lease.PropertyName, lease.UnitNumber, "Occupied", docRef.Id);
                    await SeedPaymentsAsync(docRef.Id, lease.MonthlyRent, lease.StartDate);
                }
            }

            private async Task SeedPaymentsAsync(string leaseId, double amount, DateTime startDate)
            {
                var payments = new List<Payment>();
                for (var i = 0; i < 4; i++)
                {
                    payments.Add(new Payment
                    {
                        LeaseId = leaseId,
                        PaymentDate = startDate.AddMonths(i),
                        Amount = amount,
                        Method = "EFT",
                        Status = "Paid",
                        Reference = $"PMT-{leaseId}-{i + 1}",
                        CreatedAt = DateTime.UtcNow.AddMonths(-i)
                    });
                }

                var batch = _firestoreDb.StartBatch();
                foreach (var payment in payments)
                {
                    var docRef = _firestoreDb.Collection("payments").Document();
                    batch.Set(docRef, payment);
                }

                await batch.CommitAsync();
            }

            private async Task RefreshLeaseStatusesAsync()
            {
                var snapshot = await _firestoreDb.Collection("leases").GetSnapshotAsync();
                var batch = _firestoreDb.StartBatch();
                var updated = false;

                foreach (var doc in snapshot.Documents)
                {
                    if (!doc.Exists)
                    {
                        continue;
                    }

                    var lease = doc.ConvertTo<Lease>();
                    lease.Id ??= doc.Id;
                    var status = CalculateLeaseStatus(lease);
                    if (!string.Equals(status, lease.Status, StringComparison.OrdinalIgnoreCase))
                    {
                        updated = true;
                        var unitStatus = status == "Expired" ? "Vacant" : "Occupied";
                        batch.Update(doc.Reference, new Dictionary<string, object>
                        {
                        { nameof(Lease.Status), status },
                        { nameof(Lease.UnitStatus), unitStatus },
                        { nameof(Lease.UpdatedAt), DateTime.UtcNow }
                    });

                        var unitDoc = _firestoreDb.Collection("units").Document(BuildUnitDocId(lease.PropertyName, lease.UnitNumber));
                        batch.Set(unitDoc, new Dictionary<string, object>
                    {
                        { "PropertyName", lease.PropertyName },
                        { "UnitNumber", lease.UnitNumber },
                        { "Status", unitStatus },
                        { "LeaseId", unitStatus == "Occupied" ? lease.Id : string.Empty },
                        { "UpdatedAt", Timestamp.FromDateTime(DateTime.UtcNow) }
                    }, SetOptions.MergeAll);
                    }
                }

                if (updated)
                {
                    await batch.CommitAsync();
                }
            }

            private static DateTime NormalizeDate(DateTime date)
            {
                var dateOnly = date.Date;
                return dateOnly.Kind == DateTimeKind.Utc ? dateOnly : DateTime.SpecifyKind(dateOnly, DateTimeKind.Utc);
            }
        }
    }
