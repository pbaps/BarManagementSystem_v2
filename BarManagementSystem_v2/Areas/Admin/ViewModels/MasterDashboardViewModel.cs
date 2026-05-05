using System;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class MasterDashboardViewModel
    {
        // إحصائيات عامة
        public int TotalAdvocates { get; set; }
        public int TotalTrainees { get; set; }
        public int SuspendedMembers { get; set; }

        // إحصائيات تشغيلية
        public int PendingOathRequests { get; set; }
        public int PendingResearches { get; set; }

        // إحصائيات مالية (مبسطة للوحة الرئيسية)
        public int TodayReceiptsCount { get; set; }
        public decimal TodayRevenue { get; set; }
    }
}