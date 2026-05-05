using System.ComponentModel.DataAnnotations;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class OathRequestViewModel
    {
        [Required]
        public int TraineeId { get; set; }

        [Display(Name = "اسم المتدرب")]
        public string TraineeName { get; set; }

        [Display(Name = "رقم الهوية")]
        public string NationalIdNumber { get; set; }

        // 💡 استخدام HttpPostedFileBase لاستقبال الملفات المرفوعة من المستخدم
        [Required(ErrorMessage = "يرجى إرفاق نموذج انتهاء التمرين (الـ 7 أوراق).")]
        [Display(Name = "نموذج انتهاء التمرين (PDF)")]
        public HttpPostedFileBase CompletionFormFile { get; set; }

        [Required(ErrorMessage = "يرجى إرفاق شهادة المشرف بإنهاء التدريب.")]
        [Display(Name = "شهادة المشرف (PDF)")]
        public HttpPostedFileBase SupervisorCertificateFile { get; set; }

        [Display(Name = "ملاحظات إضافية (اختياري)")]
        public string Notes { get; set; }

        [Display(Name = "تأجيل إصدار المطالبة المالية (ذمة)")]
        public bool DeferPayment { get; set; }
    }
}