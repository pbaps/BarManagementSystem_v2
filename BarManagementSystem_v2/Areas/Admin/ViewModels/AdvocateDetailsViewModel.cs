using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class AdvocateDetailsViewModel
    {
        public GraduateApplication Advocate { get; set; }

        // بيانات محسوبة للسهولة
        public int Age => Advocate.BirthDate != null ? (DateTime.Now.Year - Advocate.BirthDate.Year) : 0;
        public int YearsOfPractice => Advocate.PracticeStartDate.HasValue ? (DateTime.Now.Year - Advocate.PracticeStartDate.Value.Year) : 0;

        // سجل طلبات اليمين/الجلسات لربط الشهادة بالجلسة الصحيحة
        public List<OathRequest> OathHistory { get; set; }
    }
}