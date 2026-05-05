using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.ExamPortal.ViewModels
{
    // تسجيل الدخول
    public class ExamLoginViewModel
    {
        [Required(ErrorMessage = "رقم الهوية مطلوب")]
        [Display(Name = "رقم الهوية")]
        public string NationalId { get; set; }

        [Required(ErrorMessage = "كلمة المرور مطلوبة")]
        [DataType(DataType.Password)]
        [Display(Name = "كلمة المرور")]
        public string Password { get; set; }
    }

    // لوحة التحكم (الداشبورد)
    public class ExamDashboardViewModel
    {
        public string TraineeName { get; set; }
        public List<ExamEnrollment> ActiveExams { get; set; }
        public List<ExamEnrollment> FinishedExams { get; set; }
    }

    // أداء الامتحان (الشاشة الرئيسية)
    public class TakeExamViewModel
    {
        public int EnrollmentId { get; set; }
        public string ExamTitle { get; set; }
        public int TotalQuestions { get; set; }
        public int CurrentQuestionIndex { get; set; }
        public Question CurrentQuestion { get; set; }
        public TraineeAnswer SavedAnswer { get; set; } // الإجابة السابقة إن وجدت
        public DateTime EndTime { get; set; }
    }
}