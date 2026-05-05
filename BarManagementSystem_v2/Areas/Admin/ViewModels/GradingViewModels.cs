using System.ComponentModel.DataAnnotations;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    // 1. لعرض المهام في لوحة تحكم المصحح
    public class GradingTaskViewModel
    {
        public int QuestionId { get; set; }
        public string ExamTitle { get; set; }
        public string QuestionText { get; set; }
        public int TotalPapers { get; set; } // عدد الأوراق الكلي
        public int GradedCount { get; set; } // ما تم تصحيحه
        public int PendingCount { get; set; } // المتبقي
        public double MaxPoints { get; set; }
    }

    // 2. لعرض ورقة الإجابة الفردية (بدون اسم الطالب)
    public class GradePaperViewModel
    {
        public int AnswerId { get; set; } // ID الخاص بـ TraineeAnswer
        public string QuestionText { get; set; }
        public string StudentAnswer { get; set; } // EssayAnswerText
        public double MaxPoints { get; set; }
        public int RemainingCount { get; set; }

        [Required(ErrorMessage = "يرجى إدخال الدرجة")]
        [Range(0, 1000, ErrorMessage = "الدرجة غير صحيحة")]
        public double Score { get; set; }
    }

    // 3. لتوزيع المصححين (للمدير)
    // 3. لتوزيع المصححين (للمدير) - تم تعديل الأسماء لتطابق الـ View
    public class AssignGraderViewModel
    {
        public int ExamId { get; set; }
        public string ExamTitle { get; set; }

        // 💡 تم تغيير الاسم من EssayQuestions إلى EssayQuestions لتطابق دقيق
        public System.Collections.Generic.List<EssayQuestionGraderAssignment> EssayQuestions { get; set; } = new System.Collections.Generic.List<EssayQuestionGraderAssignment>();
    }

    // 💡 تم تغيير الاسم من QuestionGraderItem إلى EssayQuestionGraderAssignment
    public class EssayQuestionGraderAssignment
    {
        public int QuestionId { get; set; }
        public string QuestionText { get; set; }
        public double Points { get; set; }

        [Display(Name = "المصحح")]
        public int? AssignedGraderId { get; set; }
    }

    public class QuestionGraderItem
    {
        public int QuestionId { get; set; }
        public string QuestionText { get; set; }
        public double Points { get; set; }
       
        public int? AssignedGraderId { get; set; }
    }
}