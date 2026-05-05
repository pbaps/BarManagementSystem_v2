using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity;
using System.Data.Entity.ModelConfiguration.Conventions;

namespace BarManagementSystem_v2.Models
{
    // =========================================================
    // 1. سياق قاعدة البيانات (Database Context)
    // =========================================================
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext() : base("DefaultConnection")
        {
        }
        public DbSet<Cheque> Cheques { get; set; }
        // ==========================================
        // جداول الخريجين والمنتسبين
        // ==========================================
        public DbSet<GraduateApplication> GraduateApplications { get; set; }
        public DbSet<ContactInfo> ContactInfos { get; set; }
        public DbSet<Qualification> Qualifications { get; set; }
        public DbSet<QualificationType> QualificationTypes { get; set; }
        public DbSet<Attachment> Attachments { get; set; }
        public DbSet<AttachmentType> AttachmentTypes { get; set; }

        // ==========================================
        // جداول الـ Lookup والثوابت
        // ==========================================
        public DbSet<ApplicationStatus> ApplicationStatuses { get; set; }
        public DbSet<NationalIdType> NationalIdTypes { get; set; }
        public DbSet<Gender> Genders { get; set; }
        public virtual DbSet<BoardMember> BoardMembers { get; set; }
        public DbSet<SystemSetting> SystemSettings { get; set; }

        // ==========================================
        // جداول النظام الأساسية والصلاحيات
        // ==========================================
        public DbSet<User> Users { get; set; }
        public DbSet<UserType> UserTypes { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<UserTypePermission> UserTypePermissions { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        // ==========================================
        // جداول الامتحانات والتقييم الأساسية
        // ==========================================
        public DbSet<ExamType> ExamTypes { get; set; }
        public DbSet<Exam> Exams { get; set; }
        public DbSet<QuestionType> QuestionTypes { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<Answer> Answers { get; set; }
        public DbSet<ExamApplication> ExamApplications { get; set; }
        public DbSet<ExamQualification> ExamQualifications { get; set; }
        public DbSet<ExamEnrollment> ExamEnrollments { get; set; }
        public DbSet<TraineeAnswer> TraineeAnswers { get; set; }
        public DbSet<ManualGrade> ManualGrades { get; set; }
        // ==========================================
        // 💡💡 جداول التدريب واللجان (الجديدة) 💡💡
        // ==========================================

        // لجان الشفوي
        public DbSet<OralExamCommittee> OralExamCommittees { get; set; }
        public DbSet<OralExamCommitteeMember> OralExamCommitteeMembers { get; set; }
        public DbSet<OralExamEnrollment> OralExamEnrollments { get; set; }

        // الأبحاث ولجان المناقشة
        public DbSet<LegalResearch> LegalResearches { get; set; }
        public DbSet<DiscussionCommittee> DiscussionCommittees { get; set; }
        public DbSet<CommitteeMember> CommitteeMembers { get; set; }
        public DbSet<CommitteeDecision> CommitteeDecisions { get; set; }

        // الدورات التدريبية والحضور
        public DbSet<TrainingCourse> TrainingCourses { get; set; }
        public DbSet<TrainingSession> TrainingSessions { get; set; }
        public DbSet<TraineeAttendance> TraineeAttendances { get; set; }
        public DbSet<TrainingLog> TrainingLogs { get; set; } // إن وجد كجدول منفصل

        // سجلات إدارة المتدرب (نقل، إيقاف، يمين)
        public DbSet<SupervisorChangeRequest> SupervisorChangeRequests { get; set; }
        public DbSet<SupervisorHistory> SupervisorHistories { get; set; }
        public DbSet<TraineeSuspension> TraineeSuspensions { get; set; }
 
        public DbSet<TraineeRenewal> TraineeRenewals { get; set; }

        // ==========================================
        // الجداول المالية والمحاسبية (Financial Module)
        // ==========================================
        public DbSet<Account> Accounts { get; set; }
        public DbSet<BankAccount> BankAccounts { get; set; }
        public DbSet<FeeType> FeeTypes { get; set; }
        public DbSet<Currency> Currencies { get; set; }

        public DbSet<PaymentVoucher> PaymentVouchers { get; set; }
        public DbSet<VoucherDetail> VoucherDetails { get; set; }
      public DbSet<Receipt> Receipts { get; set; }
        public DbSet<DeferredFee> DeferredFees { get; set; } // الرسوم المؤجلة

        public DbSet<JournalEntry> JournalEntries { get; set; }
        public DbSet<JournalEntryDetail> JournalEntryDetails { get; set; }
        public DbSet<OathRequest> OathRequests { get; set; }

        public DbSet<AdvocateLedger> AdvocateLedgers { get; set; }
 

        // جدول جلسات أداء اليمين
        public DbSet<OathCeremony> OathCeremonies { get; set; }

        public DbSet<BenefitType> BenefitTypes { get; set; }
        public DbSet<LawyerHeir> LawyerHeirs { get; set; }
        public DbSet<BenefitRequest> BenefitRequests { get; set; }

        // ==========================================
        // 💡 إضافة جداول نظام التقاعد والورثة الجديدة
        // ==========================================
 
        public DbSet<HeirDocument> HeirDocuments { get; set; }
        public DbSet<PensionSetting> PensionSettings { get; set; }
        public DbSet<PensionCase> PensionCases { get; set; }

        // ==========================================
        // 💡 إضافة جداول نظام التصديقات والوكالات
        // ==========================================
        public DbSet<ContractExemptionReason> ContractExemptionReasons { get; set; }
        public DbSet<MinorRelationship> MinorRelationships { get; set; }
        public DbSet<PartyRole> PartyRoles { get; set; }
        public DbSet<Province> Provinces { get; set; }

        public DbSet<ContractType> ContractTypes { get; set; }
        public DbSet<ContractTransaction> ContractTransactions { get; set; }
        public DbSet<TransactionParty> TransactionParties { get; set; }
        public DbSet<PassportMinor> PassportMinors { get; set; }

        // ========================================================
        // 💡 1. جداول اللجان والتحقيق (Committees & Cases)
        // ========================================================
        public DbSet<Committee> Committees { get; set; }
        public DbSet<CommitteePanelMember> CommitteePanelMembers { get; set; }
        public DbSet<CommitteeMeeting> CommitteeMeetings { get; set; }
        public DbSet<CommitteeCase> CommitteeCases { get; set; }
        public DbSet<CaseSession> CaseSessions { get; set; }
        public DbSet<CaseDocument> CaseDocuments { get; set; }

        // ========================================================
        // 💡 2. جداول مجلس النقابة وجدول الأعمال (Council & Agenda)
        // ========================================================
        public DbSet<CouncilSession> CouncilSessions { get; set; }
        public DbSet<SessionAttendance> SessionAttendances { get; set; }
        public DbSet<AgendaItem> AgendaItems { get; set; }
        public DbSet<AgendaAttachment> AgendaAttachments { get; set; }

        public DbSet<StampContractor> StampContractors { get; set; }
        public DbSet<StampBook> StampBooks { get; set; }
        public DbSet<Stamp> Stamps { get; set; }
        public DbSet<StampSale> StampSales { get; set; }

        public DbSet<StampBookIssuance> StampBookIssuances { get; set; }

        public DbSet<FiscalYear> FiscalYears { get; set; }

        // ==========================================
        // جداول نظام القروض (Loans Module)
        // ==========================================
        public DbSet<LoanType> LoanTypes { get; set; }
        public DbSet<LoanApplication> LoanApplications { get; set; }
        public DbSet<Guarantor> Guarantors { get; set; }
        public DbSet<LoanInstallment> LoanInstallments { get; set; }

        public DbSet<ExpenseVoucher> ExpenseVouchers { get; set; }
        public DbSet<ExpenseVoucherDetail> ExpenseVoucherDetails { get; set; }

        // --- نظام الموارد البشرية والرواتب (HR & Payroll) ---
        // --- نظام الموارد البشرية والرواتب (HR & Payroll) ---
        public DbSet<HR.Employee> Employees { get; set; }
        public DbSet<HR.EmployeeJobTitle> EmployeeJobTitles { get; set; }
        public DbSet<HR.EmployeeQualification> EmployeeQualifications { get; set; }
        public DbSet<HR.AllowanceType> AllowanceTypes { get; set; }
        public DbSet<HR.EmployeeAllowance> EmployeeAllowances { get; set; }
        public DbSet<HR.EmployeeDeduction> EmployeeDeductions { get; set; }
        public DbSet<HR.EmployeeAdvance> EmployeeAdvances { get; set; }
        public DbSet<HR.AttendanceRecord> AttendanceRecords { get; set; }
        public DbSet<HR.Payroll> Payrolls { get; set; }
        public DbSet<HR.PayrollDetail> PayrollDetails { get; set; }

        public DbSet<HR.LeaveType> LeaveTypes { get; set; }
        public DbSet<HR.EmployeeLeaveBalance> EmployeeLeaveBalances { get; set; }
        public DbSet<HR.LeaveRequest> LeaveRequests { get; set; }
        public DbSet<HR.OfficialHoliday> OfficialHolidays { get; set; }
        public DbSet<HR.ExcuseRequest> ExcuseRequests { get; set; }


        public DbSet<CouncilRequest> CouncilRequests { get; set; }
 



        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            // منع تحويل الأسماء إلى الجمع في SQL
            modelBuilder.Conventions.Remove<PluralizingTableNameConvention>();

            // منع الحذف المتسلسل لتجنب مشاكل العلاقات (Cascade Delete)
            modelBuilder.Conventions.Remove<OneToManyCascadeDeleteConvention>();

            base.OnModelCreating(modelBuilder);
        }

        public static ApplicationDbContext Create()
        {
            return new ApplicationDbContext();
        }
    }

    // =========================================================
    // 2. جداول المستخدمين والأدوار
    // =========================================================

    [Table("UserTypes")]
    public class UserType
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "اسم الصلاحية (عربي)")]
        public string NameArabic { get; set; } // مثال: مدير النظام

        [Display(Name = "اسم الصلاحية (إنجليزي)")]
        public string NameEnglish { get; set; } // مثال: Admin

        // العلاقة مع المستخدمين
        public virtual ICollection<User> Users { get; set; }

        // العلاقة مع الصلاحيات (ربط الصلاحيات بالدور)
        public virtual ICollection<UserTypePermission> UserTypePermissions { get; set; }
    }

    [Table("Users")]
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "الاسم الكامل")]
        public string FullName { get; set; }

        [Required]
        [StringLength(50)]
        [Index(IsUnique = true)] // يمنع تكرار اسم المستخدم
        public string Username { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        public string IdentificationNumber { get; set; } // رقم الهوية/العضوية

        [Required]
        public string HashedPassword { get; set; }

        public string ProfilePicturePath { get; set; }

        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // الربط مع نوع المستخدم
        public int UserTypeId { get; set; }

        [ForeignKey("UserTypeId")]
        public virtual UserType UserType { get; set; }

        // 💡 الحقل الجديد: لربط الحساب بسجل عضو المجلس 💡
        [Display(Name = "ارتباط بعضو مجلس (إن وجد)")]
        public int? BoardMemberId { get; set; }

        [ForeignKey("BoardMemberId")]
        public virtual BoardMember BoardMember { get; set; }



        // استعادة كلمة المرور
        public string ResetPasswordToken { get; set; }
        public DateTime? ResetPasswordTokenExpiration { get; set; }
    }

    // =========================================================
    // 3. جداول الصلاحيات (النظام المعتمد في المتحكم)
    // =========================================================

    // تعريف الصلاحية نفسها (مثل: إضافة مستخدم، حذف سند)
    [Table("Permissions")]
    public class Permission
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } // الاسم البرمجي: Users_Create

        [StringLength(100)]
        public string Description { get; set; } // الاسم للعرض: إضافة مستخدم جديد

        [StringLength(50)]
        public string Module { get; set; } // القسم: إدارة المستخدمين، المالية، إلخ
    }

    // جدول الربط: ما هي الصلاحيات التي يمتلكها هذا الدور؟
    [Table("UserTypePermissions")]
    public class UserTypePermission
    {
        [Key]
        public int Id { get; set; }

        public int UserTypeId { get; set; }
        public int PermissionId { get; set; }

        [ForeignKey("UserTypeId")]
        public virtual UserType UserType { get; set; }

        [ForeignKey("PermissionId")]
        public virtual Permission Permission { get; set; }
    }

    // =========================================================
    // 4. سجل النشاطات (Audit Log)
    // =========================================================

    [Table("AuditLogs")]
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }

        public int? UserId { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.Now;

        public string Action { get; set; }      // Login, Create, Delete
        public string Controller { get; set; }
        public string Details { get; set; }
        public string IpAddress { get; set; }

        [ForeignKey("UserId")]
        public virtual User User { get; set; }
    }
}