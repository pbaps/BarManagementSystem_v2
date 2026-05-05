using BarManagementSystem_v2.Models;
using System.Collections.Generic;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class FinancialDashboardViewModel
    {
        public decimal TodayRevenue { get; set; }
        public decimal CurrentMonthRevenue { get; set; }
        public int TotalReceiptsThisMonth { get; set; }
        public int PendingVouchersCount { get; set; }

        // جلب آخر الإيصالات لعرضها في الشاشة
        public List<Receipt> RecentReceipts { get; set; }
    }
}