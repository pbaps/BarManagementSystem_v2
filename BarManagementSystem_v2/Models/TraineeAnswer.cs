using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarManagementSystem_v2.Models
{
    [Table("TraineeAnswers")]
    public class TraineeAnswer
    {
        [Key]
        public int Id { get; set; }

        public int ExamEnrollmentId { get; set; }
        [ForeignKey("ExamEnrollmentId")]
        public virtual ExamEnrollment ExamEnrollment { get; set; }

        public int QuestionId { get; set; }
        [ForeignKey("QuestionId")]
        public virtual Question Question { get; set; }

        // الإجابة المختارة (للأسئلة الموضوعية)
        public int? SelectedAnswerId { get; set; }
        [ForeignKey("SelectedAnswerId")]
        public virtual Answer SelectedAnswer { get; set; }

        // الإجابة النصية (للأسئلة المقالية)
        public string EssayAnswerText { get; set; }

        // 🔥🔥🔥 الإضافات الجديدة للتصحيح اليدوي 🔥🔥🔥

        // الدرجة التي وضعها المصحح لهذا السؤال تحديداً
        public double? Score { get; set; }

        // هل تم الانتهاء من تصحيح هذا السؤال؟
        public bool IsGraded { get; set; }


    }
}