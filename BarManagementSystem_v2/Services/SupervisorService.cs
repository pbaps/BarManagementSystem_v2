using BarManagementSystem_v2.Models;
using System;
using System.Data.Entity;
using System.Linq;

namespace BarManagementSystem_v2.Services
{
    public class SupervisorService : IDisposable
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        public (bool IsEligible, string Message) CheckEligibility(int lawyerId)
        {
            // 1. جلب بيانات المحامي مع حالته النقابية
            var lawyer = db.GraduateApplications
                .Include(g => g.ApplicationStatus)
                .FirstOrDefault(g => g.Id == lawyerId);

            if (lawyer == null)
                return (false, "رقم الهوية المدخل غير موجود في سجلات النقابة.");

            // =======================================================
            // الشرط الأول: أن يكون محامياً مزاولاً
            // =======================================================
            if (lawyer.ApplicationStatus == null || lawyer.ApplicationStatus.Name != "محامي مزاول")
            {
                return (false, "عذراً، هذا المحامي غير مزاول. (حالته الحالية: " + (lawyer.ApplicationStatus?.Name ?? "غير محدد") + ")");
            }

            // =======================================================
            // الشرط الثاني: 5 سنوات مزاولة فعلية (من تاريخ المزاولة لليوم)
            // =======================================================
            if (!lawyer.PracticeStartDate.HasValue)
            {
                return (false, "لا يوجد تاريخ بداية مزاولة مسجل لهذا المحامي في النظام.");
            }

            // حساب الفرق بين تاريخ اليوم وتاريخ المزاولة
            DateTime fiveYearsAgo = DateTime.Now.AddYears(-5);
            if (lawyer.PracticeStartDate.Value > fiveYearsAgo)
            {
                // لم يتجاوز 5 سنوات
                int years = DateTime.Now.Year - lawyer.PracticeStartDate.Value.Year;
                return (false, $"لم يكمل المحامي 5 سنوات في المزاولة. (مضى على مزاولته تقريباً {years} سنوات فقط).");
            }

            // =======================================================
            // الشرط الثالث: عدد المتدربين على اسمه بحد أقصى (2)
            // =======================================================
            // نحسب المتدربين "النشطين" فقط (الذين لم ينهوا تدريبهم بعد)
            var activeTrainingStatuses = new[]
            {
                "متدرب مقيد",
                "قيد المراجعة المبدئية",
                "بانتظار رفع النموذج الموقع",
                "بانتظار الاعتماد النهائي",
                "بانتظار دفع الرسوم",
                "بانتظار الدفع"
            };

            int activeTraineesCount = db.GraduateApplications
                .Count(t => t.SupervisorId == lawyerId && activeTrainingStatuses.Contains(t.ApplicationStatus.Name));

            if (activeTraineesCount >= 2)
            {
                return (false, "لقد استنفذ المحامي الحد الأقصى المسموح به للمتدربين (لديه متدربان حالياً).");
            }

            // =======================================================
            // إذا اجتاز جميع الشروط بنجاح
            // =======================================================
            return (true, "المحامي مطابق للشروط ومؤهل للتدريب.");
        }

        public void Dispose()
        {
            db.Dispose();
        }
    }
}