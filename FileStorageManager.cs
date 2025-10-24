using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Contract_Monthly_Claim_System;
using Newtonsoft.Json;

namespace MonthlyClaimSystem
{
    public class FileStorageManager
    {
        private readonly string _documentsPath;
        private readonly DataManager _dataManager;
        private const long MAX_FILE_SIZE = 10 * 1024 * 1024; 
        private readonly string[] ALLOWED_EXTENSIONS = { ".pdf", ".docx", ".xlsx", ".jpg", ".jpeg", ".png" };

        public FileStorageManager()
        {
            _documentsPath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "SupportingDocs");
            _dataManager = new DataManager();

            if (!Directory.Exists(_documentsPath))
            {
                Directory.CreateDirectory(_documentsPath);
            }
        }

        public FileUploadResult UploadFile(string claimId, string fileName, byte[] fileData, string userId)
        {
            try
            {
                // Validate file size
                if (fileData.Length > MAX_FILE_SIZE)
                {
                    return new FileUploadResult
                    {
                        Success = false,
                        Message = $"File size exceeds the maximum limit of {MAX_FILE_SIZE / (1024 * 1024)}MB"
                    };
                }

                // Validate file extension
                string fileExtension = Path.GetExtension(fileName).ToLower();
                if (!ALLOWED_EXTENSIONS.Contains(fileExtension))
                {
                    return new FileUploadResult
                    {
                        Success = false,
                        Message = $"File type not allowed. Allowed types: {string.Join(", ", ALLOWED_EXTENSIONS)}"
                    };
                }

                // Create claim-specific folder
                string claimFolder = Path.Combine(_documentsPath, claimId);
                if (!Directory.Exists(claimFolder))
                {
                    Directory.CreateDirectory(claimFolder);
                }

                // Generate unique filename to prevent conflicts
                string uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(fileName)}";
                string filePath = Path.Combine(claimFolder, uniqueFileName);

                // Save file
                File.WriteAllBytes(filePath, fileData);

                // Update file registry
                var registry = _dataManager.LoadFileRegistry();
                string fileKey = GetFileKey(claimId, uniqueFileName);
                registry[fileKey] = new FileRegistryEntry
                {
                    FileName = fileName,
                    StoredName = uniqueFileName,
                    FilePath = filePath,
                    UploadedBy = userId,
                    UploadedAt = DateTime.Now,
                    FileSize = fileData.Length,
                    FileType = fileExtension
                }.ToJson();

                _dataManager.SaveFileRegistry(registry);

                return new FileUploadResult
                {
                    Success = true,
                    Message = "File uploaded successfully",
                    StoredFileName = uniqueFileName,
                    OriginalFileName = fileName
                };
            }
            catch (Exception ex)
            {
                return new FileUploadResult
                {
                    Success = false,
                    Message = $"Error uploading file: {ex.Message}"
                };
            }
        }

        public byte[] RetrieveFile(string claimId, string fileName)
        {
            try
            {
                // First try the new registry system
                var registry = _dataManager.LoadFileRegistry();
                string fileKey = GetFileKey(claimId, fileName);

                if (registry.ContainsKey(fileKey))
                {
                    var fileEntry = FileRegistryEntry.FromJson(registry[fileKey]);
                    if (File.Exists(fileEntry.FilePath))
                    {
                        return File.ReadAllBytes(fileEntry.FilePath);
                    }
                }

                // Fallback to old system for backward compatibility
                string filePath = Path.Combine(_documentsPath, claimId, fileName);
                if (File.Exists(filePath))
                {
                    return File.ReadAllBytes(filePath);
                }

                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error retrieving file: {ex.Message}");
                return null;
            }
        }

        public List<FileRegistryEntry> GetClaimFiles(string claimId)
        {
            try
            {
                var registry = _dataManager.LoadFileRegistry();
                var claimFiles = new List<FileRegistryEntry>();

                foreach (var entry in registry)
                {
                    if (entry.Key.StartsWith($"{claimId}_"))
                    {
                        var fileEntry = FileRegistryEntry.FromJson(entry.Value);
                        claimFiles.Add(fileEntry);
                    }
                }

                return claimFiles.OrderByDescending(f => f.UploadedAt).ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting claim files: {ex.Message}");
                return new List<FileRegistryEntry>();
            }
        }

        public bool DeleteFile(string claimId, string storedFileName)
        {
            try
            {
                var registry = _dataManager.LoadFileRegistry();
                string fileKey = GetFileKey(claimId, storedFileName);

                if (registry.ContainsKey(fileKey))
                {
                    var fileEntry = FileRegistryEntry.FromJson(registry[fileKey]);

                    // Delete physical file
                    if (File.Exists(fileEntry.FilePath))
                    {
                        File.Delete(fileEntry.FilePath);
                    }

                    // Remove from registry
                    registry.Remove(fileKey);
                    _dataManager.SaveFileRegistry(registry);

                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error deleting file: {ex.Message}");
                return false;
            }
        }

        // Keep the original StoreFile method for backward compatibility
        public string StoreFile(string claimId, string fileName, byte[] fileData)
        {
            var result = UploadFile(claimId, fileName, fileData, "system");
            return result.Success ? result.StoredFileName : null;
        }

        // Keep the original GetClaimFiles method for backward compatibility
        public List<string> GetClaimFilesLegacy(string claimId)
        {
            try
            {
                string claimFolder = Path.Combine(_documentsPath, claimId);
                if (Directory.Exists(claimFolder))
                {
                    return new List<string>(Directory.GetFiles(claimFolder));
                }
                return new List<string>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting claim files: {ex.Message}");
                return new List<string>();
            }
        }

        private string GetFileKey(string claimId, string fileName)
        {
            return $"{claimId}_{fileName}";
        }
    }

    public class FileUploadResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string StoredFileName { get; set; }
        public string OriginalFileName { get; set; }
    }

    public class FileRegistryEntry
    {
        public string FileName { get; set; }        // Original filename
        public string StoredName { get; set; }      // Unique stored filename
        public string FilePath { get; set; }        // Full path to stored file
        public string UploadedBy { get; set; }      // User ID who uploaded
        public DateTime UploadedAt { get; set; }    // Upload timestamp
        public long FileSize { get; set; }          // File size in bytes
        public string FileType { get; set; }        // File extension

        public string ToJson()
        {
            return JsonConvert.SerializeObject(this);
        }

        public static FileRegistryEntry FromJson(string json)
        {
            return JsonConvert.DeserializeObject<FileRegistryEntry>(json);
        }

        public string GetFormattedFileSize()
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = FileSize;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public class DataManager
    {
        private readonly string _dataPath;

        public DataManager()
        {
            _dataPath = Path.Combine(Directory.GetCurrentDirectory(), "Data");
        }

        public Dictionary<string, string> LoadFileRegistry()
        {
            string registryFile = Path.Combine(_dataPath, "FileRegistry.json");
            if (!File.Exists(registryFile))
                return new Dictionary<string, string>();
            string json = File.ReadAllText(registryFile);
            return JsonConvert.DeserializeObject<Dictionary<string, string>>(json)
                   ?? new Dictionary<string, string>();
        }

        public void SaveFileRegistry(Dictionary<string, string> registry)
        {
            string registryFile = Path.Combine(_dataPath, "FileRegistry.json");
            string json = JsonConvert.SerializeObject(registry, Formatting.Indented);
            File.WriteAllText(registryFile, json);
        }
    }
}
