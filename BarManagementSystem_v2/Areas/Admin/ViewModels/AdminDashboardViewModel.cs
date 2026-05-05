using BarManagementSystem_v2.Models;
using System.Collections.Generic;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class AdminDashboardViewModel
    {
        // === بياناتك القديمة ===
        public int TotalUsersCount { get; set; }
        public List<AuditLog> RecentActivities { get; set; }

        // === البيانات الجديدة (Master Dashboard) ===
        public int TotalAdvocates { get; set; }
        public int TotalTrainees { get; set; }
        public int SuspendedMembers { get; set; }

        public int PendingOathRequests { get; set; }
        public int PendingResearches { get; set; }

        public int TodayReceiptsCount { get; set; }
        public decimal TodayRevenue { get; set; } // إذا أردت إظهار إيراد اليوم
    }
}