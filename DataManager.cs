using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using Contract_Monthly_Claim_System.Models;
using Newtonsoft.Json;

namespace Contract_Monthly_Claim_System
{
    public class DataManager
    {
        private readonly string _dataPath;
        private readonly string _claimsFile;
        private readonly string _usersFile;
        private readonly string _notificationsFile;

        public DataManager()
        {
            _dataPath = Path.Combine(Directory.GetCurrentDirectory(), "Data");
            _claimsFile = Path.Combine(_dataPath, "claims.json");
            _usersFile = Path.Combine(_dataPath, "users.json");
            _notificationsFile = Path.Combine(_dataPath, "notifications.json");

            InitializeDataDirectory();
        }

        private void InitializeDataDirectory()
        {
            if (!Directory.Exists(_dataPath))
            {
                Directory.CreateDirectory(_dataPath);
            }

            // Initialize default users if not exists
            if (!File.Exists(_usersFile))
            {
                var defaultUsers = new List<User>
        {
            new User { Username = "manager", Password = "manager123", Role = UserRoles.Manager, FullName = "System Manager", Email = "manager@company.com" },
            new User { Username = "coordinator", Password = "coord123", Role = UserRoles.Coordinator, FullName = "Claim Coordinator", Email = "coordinator@company.com" },
            new User { Username = "admin", Password = "admin123", Role = UserRoles.Administrator, FullName = "System Administrator", Email = "admin@company.com" },
            new User { Username = "lecturer", Password = "lecturer123", Role = UserRoles.Lecturer, FullName = "Dr. Sarah Johnson", Email = "s.johnson@university.com" },
            new User { Username = "john", Password = "user123", Role = UserRoles.Lecturer, FullName = "John Smith", Email = "john@company.com" }
        };
                SaveUsers(defaultUsers);
            }
            string fileRegistryPath = Path.Combine(_dataPath, "file_registry.json");

            if (!File.Exists(fileRegistryPath))
            {
                SaveFileRegistry(new Dictionary<string, string>());
            }

            if (!File.Exists(_claimsFile))
            {
                SaveClaims(new List<Claim>());
            }

            if (!File.Exists(_notificationsFile))
            {
                SaveNotifications(new List<Notification>());
            }
        }

        // Add to DataManager class
        public void AddFileAttachment(string claimId, string storedFileName, string originalFileName)
        {
            var claims = LoadClaims();
            var claim = claims.FirstOrDefault(c => c.Id == claimId);
            if (claim != null)
            {
                // Initialize attachments list if null
                if (claim.FileAttachments == null)
                {
                    claim.FileAttachments = new List<FileAttachment>();
                }

                claim.FileAttachments.Add(new FileAttachment
                {
                    StoredFileName = storedFileName,
                    OriginalFileName = originalFileName,
                    UploadedAt = DateTime.Now
                });

                SaveClaims(claims);
            }
        }

        public List<FileAttachment> GetClaimAttachments(string claimId)
        {
            var claims = LoadClaims();
            var claim = claims.FirstOrDefault(c => c.Id == claimId);
            return claim?.FileAttachments ?? new List<FileAttachment>();
        }

        // Claim methods
        public List<Claim> LoadClaims()
        {
            try
            {
                if (File.Exists(_claimsFile))
                {
                    string json = File.ReadAllText(_claimsFile);
                    return JsonConvert.DeserializeObject<List<Claim>>(json) ?? new List<Claim>();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading claims: {ex.Message}");
            }
            return new List<Claim>();
        }

        public void SaveClaims(List<Claim> claims)
        {
            try
            {
                string json = JsonConvert.SerializeObject(claims, Formatting.Indented);
                File.WriteAllText(_claimsFile, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving claims: {ex.Message}");
            }
        }

        public List<User> LoadUsers()
        {
            try
            {
                if (File.Exists(_usersFile))
                {
                    string json = File.ReadAllText(_usersFile);
                    return JsonConvert.DeserializeObject<List<User>>(json) ?? new List<User>();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading users: {ex.Message}");
            }
            return new List<User>();
        }

        public void SaveUsers(List<User> users)
        {
            try
            {
                string json = JsonConvert.SerializeObject(users, Formatting.Indented);
                File.WriteAllText(_usersFile, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving users: {ex.Message}");
            }
        }

        // Notification methods
        public List<Notification> LoadNotifications()
        {
            try
            {
                if (File.Exists(_notificationsFile))
                {
                    string json = File.ReadAllText(_notificationsFile);
                    return JsonConvert.DeserializeObject<List<Notification>>(json) ?? new List<Notification>();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading notifications: {ex.Message}");
            }
            return new List<Notification>();
        }

        public void SaveNotifications(List<Notification> notifications)
        {
            try
            {
                string json = JsonConvert.SerializeObject(notifications, Formatting.Indented);
                File.WriteAllText(_notificationsFile, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving notifications: {ex.Message}");
            }
        }

        public void SaveFileRegistry(Dictionary<string, string> fileRegistry)
        {
            string fileRegistryPath = Path.Combine(_dataPath, "file_registry.json");
            try
            {
                string json = JsonConvert.SerializeObject(fileRegistry, Formatting.Indented);
                File.WriteAllText(fileRegistryPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving file registry: {ex.Message}");
            }
        }

        public User AuthenticateUser(string username, string password)
        {
            var users = LoadUsers();
            return users.FirstOrDefault(u => u.Username == username && u.Password == password);
        }

        public Claim CreateClaim(Claim claim)
        {
            var claims = LoadClaims();
            claims.Add(claim);
            SaveClaims(claims);
            return claim;
        }

        public bool UpdateClaimStatus(string claimId, string status, string changedBy, string notes = "")
        {
            var claims = LoadClaims();
            var claim = claims.FirstOrDefault(c => c.Id == claimId);

            if (claim != null)
            {
                claim.Status = status;
                claim.UpdatedAt = DateTime.Now;

                if (status == ClaimStatus.Approved)
                {
                    claim.ApprovedBy = changedBy;
                    claim.RejectedReason = string.Empty;
                }
                else if (status == ClaimStatus.Rejected)
                {
                    claim.RejectedReason = notes;
                }

                claim.StatusHistory.Add(new ClaimStatusHistory
                {
                    ClaimId = claimId,
                    Status = status,
                    ChangedBy = changedBy,
                    Notes = notes,
                    CreatedAt = DateTime.Now
                });

                SaveClaims(claims);

                // Create notification
                CreateNotification(claim.UserId, $"Your claim '{claim.Title}' has been {status.ToLower()}", "StatusUpdate");

                return true;
            }
            return false;
        }

        public void CreateNotification(string userId, string message, string type)
        {
            var notifications = LoadNotifications();
            notifications.Add(new Notification
            {
                UserId = userId,
                Message = message,
                Type = type,
                CreatedAt = DateTime.Now
            });
            SaveNotifications(notifications);
        }

        public List<Claim> GetUserClaims(string userId)
        {
            var claims = LoadClaims();
            return claims.Where(c => c.UserId == userId).OrderByDescending(c => c.CreatedAt).ToList();
        }

        public List<Claim> GetAllClaims()
        {
            return LoadClaims().OrderByDescending(c => c.CreatedAt).ToList();
        }

        public List<Notification> GetUserNotifications(string userId)
        {
            var notifications = LoadNotifications();
            return notifications.Where(n => n.UserId == userId && !n.IsRead).OrderByDescending(n => n.CreatedAt).ToList();
        }

        public void MarkNotificationAsRead(string notificationId)
        {
            var notifications = LoadNotifications();
            var notification = notifications.FirstOrDefault(n => n.Id == notificationId);
            if (notification != null)
            {
                notification.IsRead = true;
                SaveNotifications(notifications);
            }
        }
    }
}
