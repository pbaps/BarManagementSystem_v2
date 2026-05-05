using BarManagementSystem_v2.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class RecordStampSaleViewModel
    {
        [Required(ErrorMessage = "يرجى اختيار المتعهد")]
        public int ContractorId { get; set; }

        [Required(ErrorMessage = "يرجى تحديد المحامي")]
        public int LawyerId { get; set; }

        public string LawyerSearchKey { get; set; }
        public string LawyerName { get; set; }

        public string LawyerBankName { get; set; }
        public string LawyerBankBranch { get; set; }

        [Required(ErrorMessage = "الرقم التسلسلي (البداية) مطلوب")]
        public string StartSerial { get; set; }

        public string EndSerial { get; set; }

        // لعرض الطوابع المتاحة للمتعهد في الشاشة
        public List<Stamp> AvailableStamps { get; set; }
    }
}