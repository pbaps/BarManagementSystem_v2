using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    // عرض قائمة الامتحانات
 

    // إضافة/تعديل سؤال
    public class QuestionViewModel
    {
        public int Id { get; set; }
        public int ExamId { get; set; }
        public string ExamTitle { get; set; }

        [Required(ErrorMessage = "نوع السؤال مطلوب")]
        public int QuestionTypeId { get; set; }

        [Required(ErrorMessage = "نص السؤال مطلوب")]
        public string QuestionText { get; set; }

        [Required]
        [Range(0.5, 100)]
        public double Points { get; set; } = 1;

        // خيارات الإجابة (للمتعدد)
        public List<AnswerViewModel> Answers { get; set; } = new List<AnswerViewModel>
        {
            new AnswerViewModel(), new AnswerViewModel(), new AnswerViewModel(), new AnswerViewModel()
        };

        public int? CorrectAnswerIndex { get; set; }
        public bool TrueFalseAnswer { get; set; } // للصح والخطأ

        public System.Web.Mvc.SelectList QuestionTypes { get; set; }
    }

    public class AnswerViewModel
    {
        public int Id { get; set; }
        public string AnswerText { get; set; }
    }


    // ==========================================
    // 7. إدارة الامتحانات (Exam ViewModels)
    // ==========================================
    public class ExamIndexViewModel
    {
        public List<Exam> ActiveExams { get; set; }
        public List<Exam> FinishedExams { get; set; }
        public string SearchString { get; set; }
    }

    public class AssignGradersViewModel
    {
        public int ExamId { get; set; }
        public string ExamTitle { get; set; }
        public List<GraderAssignmentViewModel> Graders { get; set; }
    }

    public class GraderAssignmentViewModel
    {
        public int GraderId { get; set; }
        public string GraderName { get; set; }
        public bool IsAssigned { get; set; }
    }

    public class UploadExamResultsViewModel
    {
        public int ExamId { get; set; }
        public string ExamTitle { get; set; }

        [Required(ErrorMessage = "يرجى اختيار ملف الإكسل")]
        public System.Web.HttpPostedFileBase UploadedFile { get; set; }
    }



 

 

 

 
}