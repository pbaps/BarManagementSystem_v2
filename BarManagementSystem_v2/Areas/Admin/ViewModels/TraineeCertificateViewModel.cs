using System;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class TraineeCertificateViewModel
    {
        public string CertificateId { get; set; } // رقم الإفادة التسلسلي (مثال: 2026/1452)
        public string TraineeName { get; set; }
        public string NationalId { get; set; }
        public string SupervisorName { get; set; }
        public DateTime? TrainingStartDate { get; set; }

        // الحالات
        public string TraineeStatus { get; set; } // "متدرب مقيد" أو "متدرب موقوف"
        public DateTime? SuspensionDate { get; set; } // تاريخ الإيقاف إن وجد

        // الإنجازات
        public bool PassedWrittenExam { get; set; }
        public bool PassedOralExam { get; set; }
        public bool CompletedResearch { get; set; }

        // التوقيع الديناميكي
        public DateTime IssueDate { get; set; }
        public string BoardMemberName { get; set; } // مثال: عبد العزيز الغلاييني
        public string BoardMemberTitle { get; set; } // مثال: نائب نقيب المحامين
    }



    public class AdvocateCertificateViewModel
    {
        public string ArabicName { get; set; }
        public string EnglishName { get; set; }
        public string NationalId { get; set; }
        public string MembershipNo { get; set; } // رقم القيد الجديد (المزاولة)
        public DateTime BirthDate { get; set; }
        public DateTime PracticeStartDate { get; set; } // تاريخ التسجيل في سجل المزاولين
        public string SessionNo { get; set; } // رقم الجلسة
        public DateTime SessionDate { get; set; } // تاريخ الجلسة
        public string SignatoryName { get; set; }
        public string SignatoryTitle { get; set; }
    }





}