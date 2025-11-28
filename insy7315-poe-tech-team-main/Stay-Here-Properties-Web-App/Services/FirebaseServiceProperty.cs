using Google.Cloud.Firestore;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;

namespace StayHereProperties.Services
{
    public class FirebaseServiceProperty
    {
        private readonly FirestoreDb _db;

        public FirebaseServiceProperty(IConfiguration configuration)
        {
            var projectId = configuration["Firebase:ProjectId"] ?? configuration["Firebase:FirestoreDb"] ?? "stayhere-dev-d314f";
            var credentialPath = configuration["Firebase:ServiceAccountKeyPath"];

            if (string.IsNullOrWhiteSpace(credentialPath))
            {
                var basePath = AppDomain.CurrentDomain.BaseDirectory;
                var defaultPath = Path.Combine(basePath, "firebase-service-account.json");
                var fallbackPath = Path.Combine(basePath, "serviceAccountKey.json");
                credentialPath = File.Exists(defaultPath) ? defaultPath :
                                 File.Exists(fallbackPath) ? fallbackPath : string.Empty;
            }
            else if (!Path.IsPathRooted(credentialPath))
            {
                credentialPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, credentialPath);
            }

            if (!string.IsNullOrWhiteSpace(credentialPath) && File.Exists(credentialPath))
            {
                Environment.SetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS", credentialPath);
            }

            _db = FirestoreDb.Create(projectId);
        }

        public FirestoreDb GetDb() => _db;
    }
}