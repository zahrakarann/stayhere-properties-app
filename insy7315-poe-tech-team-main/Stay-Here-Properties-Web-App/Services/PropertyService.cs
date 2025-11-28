using Google.Cloud.Firestore;
using StayHereProperties.Models;

namespace StayHereProperties.Services
{
    public class PropertyService
    {
        private readonly FirestoreDb _db;
        private readonly ILogger<PropertyService> _logger;

        public PropertyService(FirebaseServiceProperty firebaseService, ILogger<PropertyService> logger)
        {
            _db = firebaseService.GetDb();
            _logger = logger;
        }

        // Get all properties
        public async Task<List<Property>> GetAllPropertiesAsync()
        {
            try
            {
                var snapshot = await _db.Collection("properties").GetSnapshotAsync();
                var properties = new List<Property>();

                foreach (var doc in snapshot.Documents)
                {
                    if (doc.Exists)
                    {
                        var property = doc.ConvertTo<Property>();
                        property.Id = doc.Id;

                        // Update occupied units count
                        property.OccupiedUnits = await GetOccupiedUnitsCountAsync(property.Id);

                        properties.Add(property);
                    }
                }

                return properties;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all properties");
                return new List<Property>();
            }
        }

        // Get property by ID
        public async Task<Property?> GetPropertyByIdAsync(string id)
        {
            try
            {
                var docRef = _db.Collection("properties").Document(id);
                var snapshot = await docRef.GetSnapshotAsync();

                if (!snapshot.Exists)
                {
                    return null;
                }

                var property = snapshot.ConvertTo<Property>();
                property.Id = snapshot.Id;

                // Update occupied units count
                property.OccupiedUnits = await GetOccupiedUnitsCountAsync(property.Id);

                return property;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting property {id}");
                return null;
            }
        }

        // Create new property
        public async Task<string?> CreatePropertyAsync(Property property)
        {
            try
            {
                property.CreatedAt = DateTime.UtcNow;
                property.UpdatedAt = DateTime.UtcNow;
                property.AcquisitionDate = DateTime.UtcNow;
                property.OccupiedUnits = 0;
                property.Status = "Active";

                var docRef = await _db.Collection("properties").AddAsync(property);

                // Create units for this property
                await CreateUnitsForPropertyAsync(docRef.Id, property.PropertyName, property.NumberOfUnits);

                return docRef.Id;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating property");
                return null;
            }
        }

        // Update property
        public async Task<bool> UpdatePropertyAsync(string id, Property property)
        {
            try
            {
                var docRef = _db.Collection("properties").Document(id);

                // Create update dictionary with only the fields we want to update
                var updateData = new Dictionary<string, object>
                {
                    { "PropertyName", property.PropertyName ?? string.Empty },
                    { "Address", property.Address ?? string.Empty },
                    { "City", property.City ?? string.Empty },
                    { "PostalCode", property.PostalCode ?? string.Empty },
                    { "NumberOfUnits", property.NumberOfUnits },
                    { "MonthlyRent", property.MonthlyRent },
                    { "PropertyType", property.PropertyType ?? string.Empty },
                    { "Description", property.Description ?? string.Empty },
                    { "UpdatedAt", DateTime.UtcNow }
                };

                // Add PropertyImages if they exist
                if (property.PropertyImages != null && property.PropertyImages.Any())
                {
                    updateData["PropertyImages"] = property.PropertyImages;
                }

                await docRef.UpdateAsync(updateData);

                // Check if number of units changed
                var existingUnits = await GetUnitsByPropertyIdAsync(id);
                if (existingUnits.Count != property.NumberOfUnits)
                {
                    await AdjustUnitsAsync(id, property.PropertyName, existingUnits.Count, property.NumberOfUnits);
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating property {id}: {ex.Message}");
                return false;
            }
        }

        // Delete property
        public async Task<bool> DeletePropertyAsync(string id)
        {
            try
            {
                // Delete all units first
                var units = await GetUnitsByPropertyIdAsync(id);
                var batch = _db.StartBatch();

                foreach (var unit in units)
                {
                    if (!string.IsNullOrEmpty(unit.Id))
                    {
                        var unitRef = _db.Collection("units").Document(unit.Id);
                        batch.Delete(unitRef);
                    }
                }

                // Delete property
                var propertyRef = _db.Collection("properties").Document(id);
                batch.Delete(propertyRef);

                await batch.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting property {id}");
                return false;
            }
        }

        // Get units by property ID
        public async Task<List<Unit>> GetUnitsByPropertyIdAsync(string propertyId)
        {
            try
            {
                var snapshot = await _db.Collection("units")
                    .WhereEqualTo("PropertyId", propertyId)
                    .GetSnapshotAsync();

                var units = new List<Unit>();
                foreach (var doc in snapshot.Documents)
                {
                    if (doc.Exists)
                    {
                        var unit = doc.ConvertTo<Unit>();
                        unit.Id = doc.Id;
                        units.Add(unit);
                    }
                }

                return units.OrderBy(u => u.UnitNumber).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting units for property {propertyId}");
                return new List<Unit>();
            }
        }

        // Get occupied units count
        private async Task<int> GetOccupiedUnitsCountAsync(string propertyId)
        {
            try
            {
                var snapshot = await _db.Collection("units")
                    .WhereEqualTo("PropertyId", propertyId)
                    .WhereEqualTo("Status", "Occupied")
                    .GetSnapshotAsync();

                return snapshot.Count;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting occupied units count for property {propertyId}");
                return 0;
            }
        }

        // Create units for a new property
        private async Task CreateUnitsForPropertyAsync(string propertyId, string propertyName, int numberOfUnits)
        {
            try
            {
                var batch = _db.StartBatch();

                for (int i = 1; i <= numberOfUnits; i++)
                {
                    var unit = new Unit
                    {
                        PropertyId = propertyId,
                        PropertyName = propertyName,
                        UnitNumber = $"Unit {i}",
                        Status = "Vacant",
                        Rent = 0,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    var docRef = _db.Collection("units").Document();
                    batch.Set(docRef, unit);
                }

                await batch.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error creating units for property {propertyId}");
            }
        }

        // Adjust units when number changes
        private async Task AdjustUnitsAsync(string propertyId, string propertyName, int currentCount, int newCount)
        {
            try
            {
                if (newCount > currentCount)
                {
                    // Add new units
                    var batch = _db.StartBatch();
                    for (int i = currentCount + 1; i <= newCount; i++)
                    {
                        var unit = new Unit
                        {
                            PropertyId = propertyId,
                            PropertyName = propertyName,
                            UnitNumber = $"Unit {i}",
                            Status = "Vacant",
                            Rent = 0,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };

                        var docRef = _db.Collection("units").Document();
                        batch.Set(docRef, unit);
                    }
                    await batch.CommitAsync();
                }
                else if (newCount < currentCount)
                {
                    // Remove excess vacant units only
                    var units = await GetUnitsByPropertyIdAsync(propertyId);
                    var vacantUnits = units.Where(u => u.Status == "Vacant").ToList();
                    var toRemove = currentCount - newCount;

                    if (vacantUnits.Count >= toRemove)
                    {
                        var batch = _db.StartBatch();
                        foreach (var unit in vacantUnits.Take(toRemove))
                        {
                            if (!string.IsNullOrEmpty(unit.Id))
                            {
                                var unitRef = _db.Collection("units").Document(unit.Id);
                                batch.Delete(unitRef);
                            }
                        }
                        await batch.CommitAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error adjusting units for property {propertyId}");
            }
        }

        // Get property statistics
        public async Task<PropertyStatistics> GetPropertyStatisticsAsync()
        {
            try
            {
                var properties = await GetAllPropertiesAsync();
                var totalUnits = properties.Sum(p => p.NumberOfUnits);
                var occupiedUnits = properties.Sum(p => p.OccupiedUnits);
                var vacantUnits = totalUnits - occupiedUnits;
                var monthlyRevenue = properties.Sum(p => p.TotalMonthlyRevenue);
                var occupancyRate = totalUnits > 0 ? Math.Round((double)occupiedUnits / totalUnits * 100, 1) : 0;

                return new PropertyStatistics
                {
                    TotalProperties = properties.Count,
                    TotalUnits = totalUnits,
                    OccupiedUnits = occupiedUnits,
                    VacantUnits = vacantUnits,
                    MonthlyRevenue = monthlyRevenue,
                    OccupancyRate = occupancyRate
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting property statistics");
                return new PropertyStatistics();
            }
        }
    }

    public class PropertyStatistics
    {
        public int TotalProperties { get; set; }
        public int TotalUnits { get; set; }
        public int OccupiedUnits { get; set; }
        public int VacantUnits { get; set; }
        public double MonthlyRevenue { get; set; }
        public double OccupancyRate { get; set; }
    }
}