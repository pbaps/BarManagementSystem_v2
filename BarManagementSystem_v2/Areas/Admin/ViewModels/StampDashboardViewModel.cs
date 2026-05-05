using BarManagementSystem_v2.Models;
using System.Collections.Generic;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class StampDashboardViewModel
    {
        // عرض البيانات في الجداول
        public List<StampContractor> Contractors { get; set; }
        public List<StampBook> AvailableBooks { get; set; }
        public List<StampBook> IssuedBooks { get; set; }
        public List<PaymentVoucher> PaidVouchersAwaitingIssuance { get; set; }

        // الخصائص المستخدمة في نافذة "صرف الدفاتر" (Modal)
        public int SelectedContractorId { get; set; }
        public int SelectedBookId { get; set; }
        public string VoucherId { get; set; }
    }
}