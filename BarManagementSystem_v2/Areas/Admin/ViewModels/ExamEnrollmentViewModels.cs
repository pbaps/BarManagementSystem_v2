using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    // 1. للموديل الرئيسي لتسجيل المتقدمين
    public class ExamEnrollmentViewModel
    {
        public int ExamId { get; set; }
        public string ExamTitle { get; set; }
        public string ExamTypeName { get; set; }
        public List<CandidateViewModel> Candidates { get; set; } = new List<CandidateViewModel>();
    }

    // 2. يمثل المتقدم الواحد في القائمة
    public class CandidateViewModel
    {
        public int ApplicantId { get; set; }
        public string Name { get; set; }
        public string Identifier { get; set; } // رقم الهوية أو العضوية
        public bool IsEnrolled { get; set; }   // هل هو مسجل؟
    }

    // 3. للموديل الرئيسي لرصد النتائج
    public class ExamResultsViewModel
    {
        public int ExamId { get; set; }
        public string ExamTitle { get; set; }
        public DateTime ExamDate { get; set; }
        public double TotalPossibleScore { get; set; }
        // 🔥   هل يمتلك صلاحية التعديل؟
        public bool CanEdit { get; set; }
        public bool CanApprove { get; set; }   // لاعتماد النتيجة نهائياً
        public List<EnrolledCandidateResultViewModel> Candidates { get; set; } = new List<EnrolledCandidateResultViewModel>();
    }

    // 4. يمثل نتيجة الطالب الواحد
    public class EnrolledCandidateResultViewModel
    {
        public int EnrollmentId { get; set; }
        public string ApplicantName { get; set; }
        public string ApplicantIdentifier { get; set; }
        public string ContactEmail { get; set; }
        public long? TelegramChatId { get; set; }

        public double? Score { get; set; }
        public string Result { get; set; }
        public bool IsSelected { get; set; } // للـ Checkbox

 
        public string ContactMobile { get; set; }
 
    }

    // 5. للموديل الخاص بالإضافة اليدوية
    public class ManualEnrollmentViewModel
    {
        public int ExamId { get; set; }
        public string ExamTitle { get; set; }

        [Required(ErrorMessage = "رقم الهوية مطلوب")]
        [Display(Name = "رقم الهوية")]
        public string NationalIdNumber { get; set; }

 
 

 
    }
}