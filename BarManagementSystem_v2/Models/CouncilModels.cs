using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Models
{
 

    [Table("SessionAttendances")]
    public class SessionAttendance
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("CouncilSession")]
        public int CouncilSessionId { get; set; }

        [Display(Name = "اسم العضو")]
        public string MemberName { get; set; }

        [Display(Name = "حاضر")]
        public bool IsPresent { get; set; }

        [Display(Name = "ملاحظات")]
        public string Notes { get; set; }

        public virtual CouncilSession CouncilSession { get; set; }
    }

 
    [Table("AgendaItems")]
    public class AgendaItem
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("CouncilSession")]
        public int? CouncilSessionId { get; set; }

        [Display(Name = "نوع الطلب")]
        public string RequestType { get; set; }

        [Display(Name = "المصدر")]
        public string Source { get; set; }

        [Display(Name = "العنوان")]
        public string Title { get; set; }

        [Display(Name = "التفاصيل")]
        public string Description { get; set; }

        // 👇 هنا ربطنا الطلب بالمحامي
        public int? RequesterLawyerId { get; set; }
        [ForeignKey("RequesterLawyerId")]
        public virtual GraduateApplication RequesterLawyer { get; set; }

        public string CreatedByUserId { get; set; }

        [Display(Name = "موافقة للعرض")]
        public bool IsApprovedForAgenda { get; set; }

        [Display(Name = "الموظف المختص للدراسة")]
        public string AssignedEmployeeId { get; set; }

        [Display(Name = "ملاحظات الدراسة")]
        public string EmployeeStudyNotes { get; set; }

        [Display(Name = "قرار المجلس")]
        public string CouncilDecisionType { get; set; }

        [Display(Name = "نص القرار")]
        public string DecisionText { get; set; }

        [Display(Name = "ملف القرار")]
        public string DecisionFilePath { get; set; }

        [Display(Name = "عرض للمحامي")]
        public bool IsVisibleToRequester { get; set; }

        [Display(Name = "حالة التنفيذ")]
        public string ExecutionStatus { get; set; }

        [Display(Name = "ملاحظات الموظف المنفذ")]
        [AllowHtml]
        public string EmployeeExecutionNotes { get; set; }

        [Display(Name = "مكلف بالتنفيذ")]
        public string AssignedForExecutionUserId { get; set; }

        public string AssignedMemberName { get; set; }
        public int? AssignedCommitteeId { get; set; }
        public virtual Committee AssignedCommittee { get; set; }

        public virtual CouncilSession CouncilSession { get; set; }
        public virtual ICollection<AgendaAttachment> Attachments { get; set; }
    }

    [Table("AgendaAttachments")]
    public class AgendaAttachment
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("AgendaItem")]
        public int AgendaItemId { get; set; }

        public string FileName { get; set; }
        public string FilePath { get; set; }
        public string UploadedBy { get; set; }

        public virtual AgendaItem AgendaItem { get; set; }
    }
}