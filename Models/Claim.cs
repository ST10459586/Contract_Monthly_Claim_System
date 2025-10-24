using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Contract_Monthly_Claim_System.Models
{
    public class Claim
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string UserId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal HoursWorked { get; set; }
        public decimal HourlyRate { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; } = "Pending";
        public string ApprovedBy { get; set; } = string.Empty;
        public string RejectedReason { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
        public List<ClaimStatusHistory> StatusHistory { get; set; } = new List<ClaimStatusHistory>();
        public List<FileAttachment> FileAttachments { get; set; } = new List<FileAttachment>();
    }

    public class FileAttachment
    {
        public string StoredFileName { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; } = DateTime.Now;
    }

    public class ClaimStatusHistory
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string ClaimId { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string ChangedBy { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}