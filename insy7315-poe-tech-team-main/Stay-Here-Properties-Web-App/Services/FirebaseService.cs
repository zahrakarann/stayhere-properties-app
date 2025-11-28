using Google.Cloud.Firestore;
using System;

namespace StayHereProperties.Services
{
    public class FirebaseService
    {
        private FirestoreDb _db;

        public FirebaseService()
        {
            var path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "serviceAccountKey.json");
            Environment.SetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS", path);
            _db = FirestoreDb.Create("stayhere-dev-d314f");
        }

        public FirestoreDb GetDb() => _db;
    }
}
