using Microsoft.AspNetCore.Mvc;
using StayHereProperties.Models;
using Google.Cloud.Firestore;
using System.IO;
using StayHereProperties.Services;

namespace StayHereProperties.Controllers
{
    public class AdminController : Controller
    {
        private readonly FirestoreDb _firestoreDb;

        public AdminController(FirebaseService firebaseService)
        {
            _firestoreDb = firebaseService.GetDb();
        }

        // GET: Users
        public async Task<IActionResult> Users()
        {
            var usersRef = _firestoreDb.Collection("users");
            var snapshot = await usersRef.GetSnapshotAsync();

            var usersList = snapshot.Documents.Select(doc => new User
            {
                Id = doc.Id,
                Name = doc.ContainsField("Name") ? doc.GetValue<string>("Name") : "",
                Email = doc.ContainsField("Email") ? doc.GetValue<string>("Email") : "",
                Role = doc.ContainsField("Role") ? doc.GetValue<string>("Role") : "",
                Status = doc.ContainsField("Status") ? doc.GetValue<bool>("Status") : false,
                CreatedAt = doc.ContainsField("CreatedAt") ? doc.GetValue<Timestamp>("CreatedAt") : Timestamp.FromDateTime(DateTime.UtcNow),
                UpdatedAt = doc.ContainsField("UpdatedAt") ? doc.GetValue<Timestamp>("UpdatedAt") : Timestamp.FromDateTime(DateTime.UtcNow)
            }).ToList();

            ViewBag.TotalUsers = usersList.Count;
            ViewBag.TotalAdmins = usersList.Count(u => u.Role == "Admin");
            ViewBag.TotalPropertyManagers = usersList.Count(u => u.Role == "PropertyManager");
            ViewBag.TotalTenants = usersList.Count(u => u.Role == "Tenant");
            ViewBag.TotalCaretakers = usersList.Count(u => u.Role == "Caretaker");

            return View(usersList);
        }

        // GET: AddUser
        public IActionResult AddUser()
        {
            ViewBag.UserId = "0";
            ViewBag.Name = "";
            ViewBag.Email = "";
            ViewBag.Role = "";
            ViewBag.Status = true; // default active
            return View("AddUser");
        }

        // GET: EditUser
        public async Task<IActionResult> EditUser(string id)
        {
            var docRef = _firestoreDb.Collection("users").Document(id);
            var snapshot = await docRef.GetSnapshotAsync();

            if (!snapshot.Exists) return NotFound();

            var user = new User
            {
                Id = snapshot.Id,
                Name = snapshot.GetValue<string>("Name"),
                Email = snapshot.GetValue<string>("Email"),
                Role = snapshot.GetValue<string>("Role"),
                Status = snapshot.GetValue<bool>("Status"),
                CreatedAt = snapshot.ContainsField("CreatedAt") ? snapshot.GetValue<Timestamp>("CreatedAt") : Timestamp.FromDateTime(DateTime.UtcNow),
                UpdatedAt = snapshot.ContainsField("UpdatedAt") ? snapshot.GetValue<Timestamp>("UpdatedAt") : Timestamp.FromDateTime(DateTime.UtcNow)
            };

            ViewBag.UserId = user.Id;
            ViewBag.Name = user.Name;
            ViewBag.Email = user.Email;
            ViewBag.Role = user.Role;
            ViewBag.Status = user.Status;

            return View();
        }

        // POST: Add/Edit User
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUser(string Id, string Name, string Email, string Role, bool Status)
        {
            if (Id == "0")
            {
                // Add user
                var usersRef = _firestoreDb.Collection("users");
                await usersRef.AddAsync(new Dictionary<string, object>
                {
                    { "Name", Name },
                    { "Email", Email },
                    { "Role", Role },
                    { "Status", Status },
                    { "CreatedAt", Timestamp.FromDateTime(DateTime.UtcNow) },
                    { "UpdatedAt", Timestamp.FromDateTime(DateTime.UtcNow) }
                });
            }
            else
            {
                // Update user
                var docRef = _firestoreDb.Collection("users").Document(Id);
                await docRef.UpdateAsync(new Dictionary<string, object>
                {
                    { "Name", Name },
                    { "Email", Email },
                    { "Role", Role },
                    { "Status", Status },
                    { "UpdatedAt", Timestamp.FromDateTime(DateTime.UtcNow) }
                });
            }

            return RedirectToAction("Users");
        }

        // POST: Delete User
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var docRef = _firestoreDb.Collection("users").Document(id);
            await docRef.DeleteAsync();
            return RedirectToAction("Users");
        }
    }
}
