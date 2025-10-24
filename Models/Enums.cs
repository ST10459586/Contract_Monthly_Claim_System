using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Contract_Monthly_Claim_System.Models
{
    public static class ClaimStatus
    {
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
    }

    public static class UserRoles
    {
        public const string Lecturer = "Lecturer";
        public const string Administrator = "Administrator";
        public const string Coordinator = "Coordinator";
        public const string Manager = "Manager";
    }
}
