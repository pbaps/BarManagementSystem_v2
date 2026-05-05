using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Web;
using System.Web.Mvc;
using BarManagementSystem_v2.Models;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    // ==========================================
    // 1. طلبات تغيير المشرف (Supervisor Requests)
    // ==========================================
    public class SupervisorRequestViewModel
    {
        public int TraineeId { get; set; }
        public string TraineeName { get; set; }

        [Display(Name = "المشرف الحالي")]
        public string CurrentSupervisorName { get; set; }

        [Display(Name = "نوع الطلب")]
        [Required(ErrorMessage = "يرجى تحديد نوع الطلب")]
        public string RequestType { get; set; }

        public int? NewSupervisorId { get; set; }

        [Display(Name = "المشرف الجديد")]
        public string SupervisorSearch { get; set; }

        [Display(Name = "مدة الوقف (بالأيام)")]
        public int? GracePeriodInDays { get; set; }

        [Display(Name = "ملاحظات / أسباب")]
        public string Reason { get; set; }

        [Display(Name = "مرفق موافقة المشرف القديم")]
        public HttpPostedFileBase OldSupervisorApprovalFile { get; set; }

        [Display(Name = "مرفق موافقة المشرف الجديد / المرفق الداعم")]
        public HttpPostedFileBase NewSupervisorApprovalFile { get; set; }

        [Display(Name = "تأجيل الدفع (تسجيل كدين مؤجل)")]
        public bool DeferPayment { get; set; }
    }

    // ==========================================
    // 2. لجان الأبحاث القانونية (Research Committees)
    // ==========================================
    public class CommitteeViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم اللجنة مطلوب")]
        [Display(Name = "اسم اللجنة")]
        public string CommitteeName { get; set; }

        [Display(Name = "تاريخ التشكيل")]
        [DataType(DataType.Date)]
        public DateTime FormationDate { get; set; } = DateTime.Now;

        [Display(Name = "لجنة فعالة")]
        public bool IsActive { get; set; } = true;

        public int MemberCount { get; set; }
        public int AssignedResearchesCount { get; set; }

        public SelectList AvailableMembers { get; set; }
        public List<CommitteeMemberSelection> Members { get; set; } = new List<CommitteeMemberSelection>();
    }

    public class CommitteeMemberSelection
    {
        public int MemberLawyerId { get; set; }
        public string Role { get; set; }
    }

    public class CommitteeDetailsViewModel
    {
        public int CommitteeId { get; set; }
        public string CommitteeName { get; set; }
        public DateTime FormationDate { get; set; }
        public bool IsActive { get; set; }
        public List<CommitteeMember> Members { get; set; }
        public List<LegalResearch> AssignedResearches { get; set; }

        // الحقول المطلوبة لتعيين الأبحاث للجنة
        public IEnumerable<SelectListItem> AvailableResearches { get; set; }
        public List<int> SelectedResearchIds { get; set; } = new List<int>();
    }

    // ==========================================
    // 3. لجان الاختبار الشفوي (Oral Exam Committees)
    // ==========================================
    public class OralExamCommitteeViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم اللجنة مطلوب")]
        [Display(Name = "اسم اللجنة")]
        public string CommitteeName { get; set; }

        [Display(Name = "تاريخ التشكيل")]
        [DataType(DataType.Date)]
        public DateTime FormationDate { get; set; } = DateTime.Now;

        [Display(Name = "لجنة فعالة")]
        public bool IsActive { get; set; } = true;

        public int MemberCount { get; set; }
        public int AssignedTraineesCount { get; set; }

        public SelectList AvailableMembers { get; set; }
        public List<string> AvailableRoles { get; set; }
        public List<CommitteeMemberSelection> Members { get; set; } = new List<CommitteeMemberSelection>();
    }

    public class OralExamDetailsViewModel
    {
        public int CommitteeId { get; set; }
        public string CommitteeName { get; set; }
        public DateTime FormationDate { get; set; }
        public bool IsActive { get; set; }
        public List<OralExamCommitteeMember> Members { get; set; }
        public List<OralExamEnrollment> EnrolledTrainees { get; set; }

        // الحقول المطلوبة لتعيين المتدربين للجنة الشفوية
        public IEnumerable<SelectListItem> AvailableTrainees { get; set; }
        public List<int> SelectedTraineeIds { get; set; } = new List<int>();

        [DataType(DataType.Date)]
        public DateTime ExamDate { get; set; } = DateTime.Now.Date;
    }

    // ==========================================
    // 4. الدورات والحضور (Training Sessions)
    // ==========================================
    public class CourseDetailsViewModel
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; }
        public int SessionId { get; set; }
        public string SessionTitle { get; set; }
        public DateTime SessionDate { get; set; }
        public List<TraineeAttendanceViewModel> Trainees { get; set; } = new List<TraineeAttendanceViewModel>();
    }

    public class TraineeAttendanceViewModel
    {
        public int TraineeId { get; set; }
        public string TraineeSerialNo { get; set; }
        public string TraineeName { get; set; }
        public bool IsAttended { get; set; }
    }

    // ==========================================
    // 5. إجراءات الأبحاث القانونية
    // ==========================================
    public class AssignCommitteeViewModel
    {
        public int ResearchId { get; set; }
        public string ResearchTitle { get; set; }
        public string TraineeName { get; set; }

        [Display(Name = "تاريخ التعيين")]
        [DataType(DataType.Date)]
        public DateTime FormationDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "يرجى اختيار لجنة المناقشة")]
        [Display(Name = "اختر اللجنة")]
        public int SelectedCommitteeId { get; set; }

        public SelectList AvailableCommittees { get; set; }
    }

    public class RecordDecisionViewModel
    {
        public int ResearchId { get; set; }
        public string ResearchTitle { get; set; }
        public string TraineeName { get; set; }
        public int CommitteeId { get; set; }

        [Required(ErrorMessage = "يرجى تحديد النتيجة")]
        [Display(Name = "النتيجة / القرار")]
        public string Result { get; set; }

        [Display(Name = "تاريخ القرار")]
        [DataType(DataType.Date)]
        public DateTime DecisionDate { get; set; } = DateTime.Now;

        [Display(Name = "ملاحظات وتوصيات اللجنة")]
        public string Notes { get; set; }
    }

    // ==========================================
    // 6. رصد نتائج الشفوي
    // ==========================================
    public class RecordOralExamResultViewModel
    {
        public int EnrollmentId { get; set; }
        public string TraineeName { get; set; }
        public string CommitteeName { get; set; }
        public int CommitteeId { get; set; }

        [Display(Name = "تاريخ الامتحان")]
        [DataType(DataType.Date)]
        public DateTime ExamDate { get; set; }

        [Required(ErrorMessage = "يرجى تحديد النتيجة")]
        [Display(Name = "النتيجة النهائية")]
        public string Result { get; set; }

        [Display(Name = "الدرجة (اختياري)")]
        public decimal? Score { get; set; }

        [Display(Name = "ملاحظات")]
        public string Notes { get; set; }
    }
}