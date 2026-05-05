using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Models
{
    [Table("Committees")]
    public class Committee
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم اللجنة مطلوب")]
        [Display(Name = "اسم اللجنة")]
        public string Name { get; set; }

        [Display(Name = "وصف اللجنة")]
        public string Description { get; set; }

        [Display(Name = "فعال")]
        public bool IsActive { get; set; }

        public virtual ICollection<CommitteePanelMember> PanelMembers { get; set; }
        public virtual ICollection<CommitteeMeeting> Meetings { get; set; }
        public virtual ICollection<CommitteeCase> Cases { get; set; }
    }

    [Table("CommitteePanelMembers")]
    public class CommitteePanelMember
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Committee")]
        public int CommitteeId { get; set; }

        [Display(Name = "المحامي")]
        public int? LawyerId { get; set; }

        [Display(Name = "الموظف")]
        public string EmployeeUserId { get; set; }

        [Required]
        [Display(Name = "المنصب")]
        public string Role { get; set; }

        [Display(Name = "تاريخ الانضمام")]
        public DateTime JoinDate { get; set; }

        public bool IsActive { get; set; }

        public virtual Committee Committee { get; set; }
    }

    [Table("CommitteeMeetings")]
    public class CommitteeMeeting
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Committee")]
        public int CommitteeId { get; set; }

        [Display(Name = "تاريخ الجلسة")]
        public DateTime MeetingDate { get; set; }

        [Display(Name = "مكان الانعقاد")]
        public string Location { get; set; }

        [Display(Name = "نص المحضر")]
        public string MinutesText { get; set; }

        [Display(Name = "ملف المحضر")]
        public string MinutesFilePath { get; set; }

        [Display(Name = "هل انتهت الجلسة؟")]
        public bool IsCompleted { get; set; }

        public virtual Committee Committee { get; set; }
    }

    [Table("CommitteeCases")]
    public class CommitteeCase
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("Committee")]
        public int CommitteeId { get; set; }

        [Display(Name = "رقم الملف/القضية")]
        public string CaseNumber { get; set; }

        [Required]
        [Display(Name = "الموضوع")]
        public string Subject { get; set; }

        [Display(Name = "جهة الورود")]
        public string SourceType { get; set; }

        [Display(Name = "اسم المشتكي/مقدم الطلب")]
        public string ComplainantName { get; set; }

        [Display(Name = "المحامي المعني")]
        public int? TargetLawyerId { get; set; }

        [Display(Name = "الحالة")]
        public string Status { get; set; }

        [Display(Name = "توصية اللجنة")]
        public string FinalRecommendation { get; set; }

        [Display(Name = "ملاحظات قرار المجلس")]
        public string CouncilDecisionNotes { get; set; }

        public DateTime CreatedDate { get; set; }

        public virtual Committee Committee { get; set; }
        public virtual ICollection<CaseSession> Sessions { get; set; }
        public virtual ICollection<CaseDocument> Documents { get; set; }
    }

    [Table("CaseSessions")]
    public class CaseSession
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("CommitteeCase")]
        public int CommitteeCaseId { get; set; }

        [Display(Name = "تاريخ الجلسة")]
        public DateTime SessionDate { get; set; }

        [Display(Name = "عنوان/غرض الجلسة")]
        public string Title { get; set; }

        [Display(Name = "محضر الجلسة")]
        public string Minutes { get; set; }

        [Display(Name = "القرار المرحلي")]
        public string InterimDecision { get; set; }

        [Display(Name = "منعقدة")]
        public bool IsCompleted { get; set; }

        public virtual CommitteeCase CommitteeCase { get; set; }
    }

    [Table("CaseDocuments")]
    public class CaseDocument
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("CommitteeCase")]
        public int CommitteeCaseId { get; set; }

        [Display(Name = "وصف المستند")]
        public string Description { get; set; }

        [Display(Name = "مسار الملف")]
        public string FilePath { get; set; }

        [Display(Name = "تاريخ الرفع")]
        public DateTime UploadDate { get; set; }

        public virtual CommitteeCase CommitteeCase { get; set; }
    }
}