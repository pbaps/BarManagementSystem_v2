using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class TraineeReviewViewModel
    {
        public int Id { get; set; }
        public string ArabicName { get; set; }
        public string EnglishName { get; set; }
        public string NationalIdNumber { get; set; }

        // 💡 السطر الناقص الذي سبب الخطأ
        public string TraineeSerialNo { get; set; }

        public DateTime BirthDate { get; set; }
        public string BirthPlace { get; set; }
        public string Nationality { get; set; }
        public string PersonalPhotoPath { get; set; }

        // حالة الطلب الحالية
        public string Status { get; set; }

        // الكائنات المرتبطة (Relations)
        public Gender Gender { get; set; }
        public ContactInfo ContactInfo { get; set; }

        public DateTime? TrainingStartDate { get; set; }
        public GraduateApplication Supervisor { get; set; }

        // القوائم والجداول
        public List<Qualification> Qualifications { get; set; } = new List<Qualification>();
        public List<Attachment> Attachments { get; set; } = new List<Attachment>();

        // --- مؤشرات الإنجاز (الجديدة) ---
        public bool IsPeriodCompleted { get; set; }
        public double NetTrainingDays { get; set; }
        public bool PassedWrittenExam { get; set; }
        public bool PassedOralExam { get; set; }
        public bool ResearchCompleted { get; set; }
        public bool HoursCompleted { get; set; }
        public double CompletedHours { get; set; }
        public double RequiredHours { get; set; }

        // --- المؤشرات المالية ---
        public bool NeedsAnnualRenewal { get; set; }
        public int PendingRenewalYear { get; set; }

        // النتيجة النهائية
        public bool IsFullyEligibleForOath { get; set; }
        public List<string> EligibilityIssues { get; set; } = new List<string>();



        // 💡 التعديل: تحويله إلى قائمة (List) لاستيعاب أكثر من سنة
        public List<int> PendingRenewalYears { get; set; } = new List<int>();

        // القوائم التاريخية
        public List<ExamEnrollment> ExamHistory { get; set; } = new List<ExamEnrollment>();
        public List<OralExamEnrollment> OralExamHistory { get; set; } = new List<OralExamEnrollment>();
        public List<LegalResearch> LegalResearches { get; set; } = new List<LegalResearch>();
    }
}