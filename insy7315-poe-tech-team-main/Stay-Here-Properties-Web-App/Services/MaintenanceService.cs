using Google.Cloud.Firestore;
using StayHereProperties.Models;

namespace StayHereProperties.Services
{
    public class MaintenanceService
    {
        private readonly FirestoreDb _firestoreDb;
        private const string CollectionName = "maintenanceTickets";

        public MaintenanceService(FirebaseServiceProperty firebaseService)
        {
            _firestoreDb = firebaseService.GetDb();
        }

        public async Task<string> CreateTicketAsync(MaintenanceTicket ticket)
        {
            var collection = _firestoreDb.Collection(CollectionName);
            var docRef = await collection.AddAsync(ticket);
            return docRef.Id;
        }

        public async Task<MaintenanceTicket> GetTicketByIdAsync(string id)
        {
            try
            {
                var docRef = _firestoreDb.Collection(CollectionName).Document(id);
                var snapshot = await docRef.GetSnapshotAsync();

                if (!snapshot.Exists)
                    return null;

                var ticket = ConvertToTicket(snapshot);
                return ticket;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting ticket {id}: {ex.Message}");
                return null;
            }
        }

        public async Task<List<MaintenanceTicket>> GetTicketsAsync(string? userId = null, string? role = null)
        {
            try
            {
                var collection = _firestoreDb.Collection(CollectionName);
                Query query = collection;

                // Only filter by role if both userId and role are provided
                if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(role))
                {
                    if (role == "Tenant")
                    {
                        query = query.WhereEqualTo("TenantId", userId);
                    }
                    else if (role == "Caretaker")
                    {
                        query = query.WhereEqualTo("AssignedToId", userId);
                    }
                }

                // Order by newest first
                query = query.OrderByDescending("ReportedDate");

                var snapshot = await query.GetSnapshotAsync();
                var tickets = new List<MaintenanceTicket>();

                foreach (var doc in snapshot.Documents)
                {
                    try
                    {
                        var ticket = ConvertToTicket(doc);
                        if (ticket != null)
                        {
                            tickets.Add(ticket);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⚠️ Error converting ticket {doc.Id}: {ex.Message}");
                        // Skip this ticket and continue with others
                    }
                }

                return tickets;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting tickets: {ex.Message}");
                return new List<MaintenanceTicket>();
            }
        }

        public async Task UpdateStatusAsync(string ticketId, string newStatus, string userId, string userName)
        {
            var docRef = _firestoreDb.Collection(CollectionName).Document(ticketId);

            // Update status and add history entry
            var historyEntry = new TicketHistory
            {
                Action = "Status Update",
                Description = $"Status changed to {newStatus}",
                Timestamp = DateTime.UtcNow,
                PerformedBy = userName
            };

            var updates = new Dictionary<string, object>
            {
                { "Status", newStatus },
                { "History", FieldValue.ArrayUnion(historyEntry) }
            };

            // Set ResolvedDate if status is Resolved
            if (newStatus == "Resolved")
            {
                updates["ResolvedDate"] = DateTime.UtcNow;
            }

            await docRef.UpdateAsync(updates);
        }

        /// <summary>
        /// Safely converts Firestore document to MaintenanceTicket
        /// Handles data inconsistencies from manual Firestore entries
        /// </summary>
        private MaintenanceTicket ConvertToTicket(DocumentSnapshot doc)
        {
            try
            {
                var data = doc.ToDictionary();

                var ticket = new MaintenanceTicket
                {
                    Id = doc.Id,
                    PropertyId = GetStringValue(data, "PropertyId"),
                    PropertyName = GetStringValue(data, "PropertyName"),
                    UnitId = GetStringValue(data, "UnitId"),
                    UnitNumber = GetStringValue(data, "UnitNumber"),
                    Category = GetStringValue(data, "Category"),
                    Urgency = GetStringValue(data, "Urgency"),
                    Title = GetStringValue(data, "Title"),
                    Description = GetStringValue(data, "Description"),
                    ContactNumber = GetStringValue(data, "ContactNumber"),
                    EmergencyAccess = GetBoolValue(data, "EmergencyAccess"),
                    TenantId = GetStringValue(data, "TenantId"),
                    TenantName = GetStringValue(data, "TenantName"),
                    AssignedToId = GetStringValue(data, "AssignedToId"),
                    AssignedToName = GetStringValue(data, "AssignedToName"),
                    Status = GetStringValue(data, "Status") ?? "Pending",
                    ReportedDate = GetDateTimeValue(data, "ReportedDate"),
                    ResolvedDate = GetNullableDateTimeValue(data, "ResolvedDate"),
                    PhotoUrls = GetListValue(data, "PhotoUrls"),
                    History = GetHistoryList(data, "History")
                };

                return ticket;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in ConvertToTicket for {doc.Id}: {ex.Message}");
                throw;
            }
        }

        // Helper methods to safely extract values
        private string GetStringValue(Dictionary<string, object> data, string key)
        {
            if (data.TryGetValue(key, out var value))
            {
                return value?.ToString() ?? string.Empty;
            }
            return string.Empty;
        }

        private bool GetBoolValue(Dictionary<string, object> data, string key)
        {
            if (data.TryGetValue(key, out var value))
            {
                if (value is bool boolValue)
                    return boolValue;
                if (bool.TryParse(value?.ToString(), out var parsed))
                    return parsed;
            }
            return false;
        }

        private DateTime GetDateTimeValue(Dictionary<string, object> data, string key)
        {
            if (data.TryGetValue(key, out var value))
            {
                if (value is Timestamp timestamp)
                    return timestamp.ToDateTime();
                if (value is DateTime dt)
                    return dt;
                if (DateTime.TryParse(value?.ToString(), out var parsed))
                    return parsed;
            }
            return DateTime.UtcNow;
        }

        private DateTime? GetNullableDateTimeValue(Dictionary<string, object> data, string key)
        {
            if (data.TryGetValue(key, out var value) && value != null)
            {
                if (value is Timestamp timestamp)
                    return timestamp.ToDateTime();
                if (value is DateTime dt)
                    return dt;
                if (DateTime.TryParse(value?.ToString(), out var parsed))
                    return parsed;
            }
            return null;
        }

        private List<string> GetListValue(Dictionary<string, object> data, string key)
        {
            if (data.TryGetValue(key, out var value) && value != null)
            {
                // Handle array format
                if (value is List<object> list)
                {
                    return list.Select(x => x?.ToString() ?? string.Empty).ToList();
                }
                // Handle string array
                if (value is string[] strArray)
                {
                    return strArray.ToList();
                }
                // Handle single string (convert to list)
                if (value is string str && !string.IsNullOrEmpty(str))
                {
                    return new List<string> { str };
                }
            }
            return new List<string>();
        }

        private List<TicketHistory> GetHistoryList(Dictionary<string, object> data, string key)
        {
            var historyList = new List<TicketHistory>();

            if (data.TryGetValue(key, out var value) && value != null)
            {
                try
                {
                    // Handle array of maps
                    if (value is List<object> list)
                    {
                        foreach (var item in list)
                        {
                            if (item is Dictionary<string, object> historyData)
                            {
                                var history = new TicketHistory
                                {
                                    Action = GetStringValue(historyData, "Action"),
                                    Description = GetStringValue(historyData, "Description"),
                                    Timestamp = GetDateTimeValue(historyData, "Timestamp"),
                                    PerformedBy = GetStringValue(historyData, "PerformedBy")
                                };
                                historyList.Add(history);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error parsing history: {ex.Message}");
                }
            }

            // If no history, add a default entry
            if (!historyList.Any())
            {
                historyList.Add(new TicketHistory
                {
                    Action = "Ticket Created",
                    Description = "Initial ticket creation",
                    Timestamp = DateTime.UtcNow,
                    PerformedBy = "System"
                });
            }

            return historyList;
        }
    }
}

//using Google.Cloud.Firestore;
//using StayHereProperties.Models;

//namespace StayHereProperties.Services
//{
//    public class MaintenanceService
//    {
//        private readonly FirestoreDb _firestoreDb;
//        private const string CollectionName = "maintenanceTickets";

//        public MaintenanceService(FirebaseServiceProperty firebaseService)
//        {
//            _firestoreDb = firebaseService.GetDb();
//        }

//        public async Task<string> CreateTicketAsync(MaintenanceTicket ticket)
//        {
//            var collection = _firestoreDb.Collection(CollectionName);
//            var docRef = await collection.AddAsync(ticket);
//            return docRef.Id;
//        }

//        public async Task<MaintenanceTicket> GetTicketByIdAsync(string id)
//        {
//            var docRef = _firestoreDb.Collection(CollectionName).Document(id);
//            var snapshot = await docRef.GetSnapshotAsync();
//            if (snapshot.Exists)
//            {
//                var ticket = snapshot.ConvertTo<MaintenanceTicket>();
//                ticket.Id = snapshot.Id;
//                return ticket;
//            }
//            return null;
//        }

//        public async Task<List<MaintenanceTicket>> GetTicketsAsync(string? userId = null, string? role = null)
//        {
//            var collection = _firestoreDb.Collection(CollectionName);
//            Query query = collection;

//            // UPDATED: Only filter by role if both userId and role are provided
//            // If either is null, return ALL tickets (for demo/testing)
//            if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(role))
//            {
//                if (role == "Tenant")
//                {
//                    // Tenants see only their own tickets
//                    query = query.WhereEqualTo("TenantId", userId);
//                }
//                else if (role == "Caretaker")
//                {
//                    // Caretakers see tasks assigned to them
//                    query = query.WhereEqualTo("AssignedToId", userId);
//                }
//                // Managers and others see all tickets (no filter)
//            }
//            // If userId or role is null, no filtering - return all tickets

//            // Order by newest first
//            query = query.OrderByDescending("ReportedDate");

//            var snapshot = await query.GetSnapshotAsync();
//            return snapshot.Documents.Select(doc =>
//            {
//                var t = doc.ConvertTo<MaintenanceTicket>();
//                t.Id = doc.Id;
//                return t;
//            }).ToList();
//        }

//        public async Task UpdateStatusAsync(string ticketId, string newStatus, string userId, string userName)
//        {
//            var docRef = _firestoreDb.Collection(CollectionName).Document(ticketId);

//            // Update status and add history entry
//            var historyEntry = new TicketHistory
//            {
//                Action = "Status Update",
//                Description = $"Status changed to {newStatus}",
//                Timestamp = DateTime.UtcNow,
//                PerformedBy = userName
//            };

//            var updates = new Dictionary<string, object>
//            {
//                { "Status", newStatus },
//                { "History", FieldValue.ArrayUnion(historyEntry) }
//            };

//            // Set ResolvedDate if status is Resolved
//            if (newStatus == "Resolved")
//            {
//                updates["ResolvedDate"] = DateTime.UtcNow;
//            }

//            await docRef.UpdateAsync(updates);
//        }
//    }
//}

//using Google.Cloud.Firestore;
//using StayHereProperties.Models;

//namespace StayHereProperties.Services
//{
//    public class MaintenanceService
//    {
//        private readonly FirestoreDb _firestoreDb;
//        private const string CollectionName = "maintenanceTickets";

//        // UPDATED CONSTRUCTOR: Uses GetDb() instead of ProjectId
//        public MaintenanceService(FirebaseServiceProperty firebaseService)
//        {
//            _firestoreDb = firebaseService.GetDb();
//        }

//        public async Task<string> CreateTicketAsync(MaintenanceTicket ticket)
//        {
//            var collection = _firestoreDb.Collection(CollectionName);
//            var docRef = await collection.AddAsync(ticket);
//            return docRef.Id;
//        }

//        public async Task<MaintenanceTicket> GetTicketByIdAsync(string id)
//        {
//            var docRef = _firestoreDb.Collection(CollectionName).Document(id);
//            var snapshot = await docRef.GetSnapshotAsync();
//            if (snapshot.Exists)
//            {
//                var ticket = snapshot.ConvertTo<MaintenanceTicket>();
//                ticket.Id = snapshot.Id;
//                return ticket;
//            }
//            return null;
//        }

//        public async Task<List<MaintenanceTicket>> GetTicketsAsync(string? userId = null, string? role = null)
//        {
//            var collection = _firestoreDb.Collection(CollectionName);
//            Query query = collection;

//            // Logic: Tenants only see their own, Caretakers see assigned, Managers see all
//            if (role == "Tenant" && !string.IsNullOrEmpty(userId))
//            {
//                query = query.WhereEqualTo("TenantId", userId);
//            }
//            else if (role == "Caretaker" && !string.IsNullOrEmpty(userId))
//            {
//                // Caretakers see tasks assigned to them OR unassigned tasks (optional logic)
//                query = query.WhereEqualTo("AssignedToId", userId);
//            }

//            // Order by newest first
//            query = query.OrderByDescending("ReportedDate");

//            var snapshot = await query.GetSnapshotAsync();
//            return snapshot.Documents.Select(doc =>
//            {
//                var t = doc.ConvertTo<MaintenanceTicket>();
//                t.Id = doc.Id;
//                return t;
//            }).ToList();
//        }

//        public async Task UpdateStatusAsync(string ticketId, string newStatus, string userId, string userName)
//        {
//            var docRef = _firestoreDb.Collection(CollectionName).Document(ticketId);

//            // Update status and add history entry
//            var historyEntry = new TicketHistory
//            {
//                Action = "Status Update",
//                Description = $"Status changed to {newStatus}",
//                Timestamp = DateTime.UtcNow,
//                PerformedBy = userName
//            };

//            await docRef.UpdateAsync(new Dictionary<string, object>
//            {
//                { "Status", newStatus },
//                { "History", FieldValue.ArrayUnion(historyEntry) },
//                { "ResolvedDate", newStatus == "Resolved" ? DateTime.UtcNow : null }
//            });
//        }
//    }
//}