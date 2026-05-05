using BarManagementSystem_v2.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class StampShareManagementViewModel
    {
        public int LawyerId { get; set; }

        [Display(Name = "اسم المحامي")]
        public string LawyerName { get; set; }

        [Display(Name = "الحالة الحالية")]
        public string LawyerStatus { get; set; }

        [Display(Name = "سبب الحجز")]
        [StringLength(500, ErrorMessage = "سبب الحجز يجب ألا يتجاوز 500 حرف")]
        public string HoldReason { get; set; }

        // قائمة بالحصص (الطوابع) التي تم حجزها مسبقاً
        public List<StampSale> HeldShares { get; set; }

        // قائمة بالحصص (الطوابع) الجاهزة للاستحقاق والدفع
        public List<StampSale> ReleasedShares { get; set; }

        // Constructor لتهيئة القوائم لتجنب خطأ NullReferenceException
        public StampShareManagementViewModel()
        {
            HeldShares = new List<StampSale>();
            ReleasedShares = new List<StampSale>();
        }
    }
}