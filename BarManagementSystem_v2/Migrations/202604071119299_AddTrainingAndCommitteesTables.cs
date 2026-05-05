namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddTrainingAndCommitteesTables : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.CommitteeDecision",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        LegalResearchId = c.Int(nullable: false),
                        Result = c.String(nullable: false, maxLength: 100),
                        DecisionDate = c.DateTime(nullable: false),
                        Notes = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.LegalResearch", t => t.LegalResearchId)
                .Index(t => t.LegalResearchId);
            
            CreateTable(
                "dbo.LegalResearch",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        Title = c.String(nullable: false, maxLength: 500),
                        SubmissionDate = c.DateTime(nullable: false),
                        Status = c.String(nullable: false, maxLength: 100),
                        FinalDocumentPath = c.String(maxLength: 500),
                        DiscussionCommitteeId = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.DiscussionCommittee", t => t.DiscussionCommitteeId)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.GraduateApplicationId)
                .Index(t => t.DiscussionCommitteeId);
            
            CreateTable(
                "dbo.DiscussionCommittee",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CommitteeName = c.String(nullable: false, maxLength: 200),
                        FormationDate = c.DateTime(nullable: false),
                        IsActive = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.CommitteeMember",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        DiscussionCommitteeId = c.Int(nullable: false),
                        MemberLawyerId = c.Int(nullable: false),
                        Role = c.String(nullable: false, maxLength: 100),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.DiscussionCommittee", t => t.DiscussionCommitteeId)
                .ForeignKey("dbo.GraduateApplication", t => t.MemberLawyerId)
                .Index(t => t.DiscussionCommitteeId)
                .Index(t => t.MemberLawyerId);
            
            CreateTable(
                "dbo.DeferredFee",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        FeeTypeId = c.Int(nullable: false),
                        Amount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Reason = c.String(),
                        DateDeferred = c.DateTime(nullable: false),
                        IsCharged = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.FeeType", t => t.FeeTypeId)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.GraduateApplicationId)
                .Index(t => t.FeeTypeId);
            
            CreateTable(
                "dbo.OathRequest",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        RequestDate = c.DateTime(nullable: false),
                        Status = c.String(nullable: false, maxLength: 100),
                        CompletionFormPath = c.String(maxLength: 500),
                        SupervisorCertificatePath = c.String(maxLength: 500),
                        CommitteeNotes = c.String(),
                        PaymentVoucherId = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.PaymentVoucher", t => t.PaymentVoucherId)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.GraduateApplicationId)
                .Index(t => t.PaymentVoucherId);
            
            CreateTable(
                "dbo.OralExamCommitteeMember",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        OralExamCommitteeId = c.Int(nullable: false),
                        MemberLawyerId = c.Int(nullable: false),
                        Role = c.String(nullable: false, maxLength: 100),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.MemberLawyerId)
                .ForeignKey("dbo.OralExamCommittee", t => t.OralExamCommitteeId)
                .Index(t => t.OralExamCommitteeId)
                .Index(t => t.MemberLawyerId);
            
            CreateTable(
                "dbo.OralExamCommittee",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CommitteeName = c.String(nullable: false, maxLength: 200),
                        FormationDate = c.DateTime(nullable: false),
                        IsActive = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.OralExamEnrollment",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        OralExamCommitteeId = c.Int(nullable: false),
                        ExamDate = c.DateTime(nullable: false),
                        Result = c.String(nullable: false, maxLength: 100),
                        Score = c.Double(),
                        Notes = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.OralExamCommittee", t => t.OralExamCommitteeId)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.GraduateApplicationId)
                .Index(t => t.OralExamCommitteeId);
            
            CreateTable(
                "dbo.SupervisorChangeRequest",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        TraineeId = c.Int(nullable: false),
                        RequestType = c.String(nullable: false),
                        OldSupervisorId = c.Int(),
                        NewSupervisorId = c.Int(),
                        Reason = c.String(),
                        RequestDate = c.DateTime(nullable: false),
                        Status = c.String(nullable: false),
                        CommitteeNotes = c.String(),
                        GracePeriodEndDate = c.DateTime(),
                        OldSupervisorApprovalPath = c.String(),
                        NewSupervisorApprovalPath = c.String(),
                        DecisionDate = c.DateTime(),
                        PaymentVoucherId = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.NewSupervisorId)
                .ForeignKey("dbo.GraduateApplication", t => t.OldSupervisorId)
                .ForeignKey("dbo.PaymentVoucher", t => t.PaymentVoucherId)
                .ForeignKey("dbo.GraduateApplication", t => t.TraineeId)
                .Index(t => t.TraineeId)
                .Index(t => t.OldSupervisorId)
                .Index(t => t.NewSupervisorId)
                .Index(t => t.PaymentVoucherId);
            
            CreateTable(
                "dbo.SupervisorHistory",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        OldSupervisorId = c.Int(),
                        NewSupervisorId = c.Int(nullable: false),
                        ChangeDate = c.DateTime(nullable: false),
                        Reason = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .ForeignKey("dbo.GraduateApplication", t => t.NewSupervisorId)
                .ForeignKey("dbo.GraduateApplication", t => t.OldSupervisorId)
                .Index(t => t.GraduateApplicationId)
                .Index(t => t.OldSupervisorId)
                .Index(t => t.NewSupervisorId);
            
            CreateTable(
                "dbo.TraineeAttendance",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        TraineeId = c.Int(nullable: false),
                        SessionId = c.Int(nullable: false),
                        AttendanceTime = c.DateTime(),
                        DurationInMinutes = c.Int(),
                        Status = c.String(nullable: false, maxLength: 50),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.TrainingSession", t => t.SessionId)
                .ForeignKey("dbo.GraduateApplication", t => t.TraineeId)
                .Index(t => t.TraineeId)
                .Index(t => t.SessionId);
            
            CreateTable(
                "dbo.TrainingSession",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        TrainingCourseId = c.Int(nullable: false),
                        SessionTitle = c.String(nullable: false, maxLength: 200),
                        InstructorName = c.String(maxLength: 150),
                        SessionDate = c.DateTime(nullable: false),
                        CreditHours = c.Double(nullable: false),
                        TeamsMeetingUrl = c.String(),
                        TeamsMeetingId = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.TrainingCourse", t => t.TrainingCourseId)
                .Index(t => t.TrainingCourseId);
            
            CreateTable(
                "dbo.TrainingCourse",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CourseName = c.String(nullable: false, maxLength: 200),
                        Description = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.TraineeRenewal",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        TraineeId = c.Int(nullable: false),
                        RenewalYear = c.Int(nullable: false),
                        ReceiptId = c.Int(),
                        RenewalDate = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Receipt", t => t.ReceiptId)
                .ForeignKey("dbo.GraduateApplication", t => t.TraineeId)
                .Index(t => t.TraineeId)
                .Index(t => t.ReceiptId);
            
            CreateTable(
                "dbo.TraineeSuspension",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        Reason = c.String(nullable: false),
                        SuspensionStartDate = c.DateTime(nullable: false),
                        SuspensionEndDate = c.DateTime(),
                        DecisionDate = c.DateTime(nullable: false),
                        CreatedByUserId = c.Int(),
                        Status = c.String(nullable: false, maxLength: 100),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Users", t => t.CreatedByUserId)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.GraduateApplicationId)
                .Index(t => t.CreatedByUserId);
            
            CreateTable(
                "dbo.TrainingLog",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        SupervisorId = c.Int(),
                        Year = c.Int(nullable: false),
                        Month = c.Int(nullable: false),
                        CasesCount = c.Int(nullable: false),
                        WorkSummary = c.String(nullable: false),
                        FilePath = c.String(),
                        Status = c.String(nullable: false, maxLength: 50),
                        SubmissionDate = c.DateTime(nullable: false),
                        SupervisorNotes = c.String(),
                        ReviewDate = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.SupervisorId)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.GraduateApplicationId)
                .Index(t => t.SupervisorId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.TrainingLog", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.TrainingLog", "SupervisorId", "dbo.GraduateApplication");
            DropForeignKey("dbo.TraineeSuspension", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.TraineeSuspension", "CreatedByUserId", "dbo.Users");
            DropForeignKey("dbo.TraineeRenewal", "TraineeId", "dbo.GraduateApplication");
            DropForeignKey("dbo.TraineeRenewal", "ReceiptId", "dbo.Receipt");
            DropForeignKey("dbo.TraineeAttendance", "TraineeId", "dbo.GraduateApplication");
            DropForeignKey("dbo.TrainingSession", "TrainingCourseId", "dbo.TrainingCourse");
            DropForeignKey("dbo.TraineeAttendance", "SessionId", "dbo.TrainingSession");
            DropForeignKey("dbo.SupervisorHistory", "OldSupervisorId", "dbo.GraduateApplication");
            DropForeignKey("dbo.SupervisorHistory", "NewSupervisorId", "dbo.GraduateApplication");
            DropForeignKey("dbo.SupervisorHistory", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.SupervisorChangeRequest", "TraineeId", "dbo.GraduateApplication");
            DropForeignKey("dbo.SupervisorChangeRequest", "PaymentVoucherId", "dbo.PaymentVoucher");
            DropForeignKey("dbo.SupervisorChangeRequest", "OldSupervisorId", "dbo.GraduateApplication");
            DropForeignKey("dbo.SupervisorChangeRequest", "NewSupervisorId", "dbo.GraduateApplication");
            DropForeignKey("dbo.OralExamCommitteeMember", "OralExamCommitteeId", "dbo.OralExamCommittee");
            DropForeignKey("dbo.OralExamEnrollment", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.OralExamEnrollment", "OralExamCommitteeId", "dbo.OralExamCommittee");
            DropForeignKey("dbo.OralExamCommitteeMember", "MemberLawyerId", "dbo.GraduateApplication");
            DropForeignKey("dbo.OathRequest", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.OathRequest", "PaymentVoucherId", "dbo.PaymentVoucher");
            DropForeignKey("dbo.DeferredFee", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.DeferredFee", "FeeTypeId", "dbo.FeeType");
            DropForeignKey("dbo.LegalResearch", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.CommitteeDecision", "LegalResearchId", "dbo.LegalResearch");
            DropForeignKey("dbo.LegalResearch", "DiscussionCommitteeId", "dbo.DiscussionCommittee");
            DropForeignKey("dbo.CommitteeMember", "MemberLawyerId", "dbo.GraduateApplication");
            DropForeignKey("dbo.CommitteeMember", "DiscussionCommitteeId", "dbo.DiscussionCommittee");
            DropIndex("dbo.TrainingLog", new[] { "SupervisorId" });
            DropIndex("dbo.TrainingLog", new[] { "GraduateApplicationId" });
            DropIndex("dbo.TraineeSuspension", new[] { "CreatedByUserId" });
            DropIndex("dbo.TraineeSuspension", new[] { "GraduateApplicationId" });
            DropIndex("dbo.TraineeRenewal", new[] { "ReceiptId" });
            DropIndex("dbo.TraineeRenewal", new[] { "TraineeId" });
            DropIndex("dbo.TrainingSession", new[] { "TrainingCourseId" });
            DropIndex("dbo.TraineeAttendance", new[] { "SessionId" });
            DropIndex("dbo.TraineeAttendance", new[] { "TraineeId" });
            DropIndex("dbo.SupervisorHistory", new[] { "NewSupervisorId" });
            DropIndex("dbo.SupervisorHistory", new[] { "OldSupervisorId" });
            DropIndex("dbo.SupervisorHistory", new[] { "GraduateApplicationId" });
            DropIndex("dbo.SupervisorChangeRequest", new[] { "PaymentVoucherId" });
            DropIndex("dbo.SupervisorChangeRequest", new[] { "NewSupervisorId" });
            DropIndex("dbo.SupervisorChangeRequest", new[] { "OldSupervisorId" });
            DropIndex("dbo.SupervisorChangeRequest", new[] { "TraineeId" });
            DropIndex("dbo.OralExamEnrollment", new[] { "OralExamCommitteeId" });
            DropIndex("dbo.OralExamEnrollment", new[] { "GraduateApplicationId" });
            DropIndex("dbo.OralExamCommitteeMember", new[] { "MemberLawyerId" });
            DropIndex("dbo.OralExamCommitteeMember", new[] { "OralExamCommitteeId" });
            DropIndex("dbo.OathRequest", new[] { "PaymentVoucherId" });
            DropIndex("dbo.OathRequest", new[] { "GraduateApplicationId" });
            DropIndex("dbo.DeferredFee", new[] { "FeeTypeId" });
            DropIndex("dbo.DeferredFee", new[] { "GraduateApplicationId" });
            DropIndex("dbo.CommitteeMember", new[] { "MemberLawyerId" });
            DropIndex("dbo.CommitteeMember", new[] { "DiscussionCommitteeId" });
            DropIndex("dbo.LegalResearch", new[] { "DiscussionCommitteeId" });
            DropIndex("dbo.LegalResearch", new[] { "GraduateApplicationId" });
            DropIndex("dbo.CommitteeDecision", new[] { "LegalResearchId" });
            DropTable("dbo.TrainingLog");
            DropTable("dbo.TraineeSuspension");
            DropTable("dbo.TraineeRenewal");
            DropTable("dbo.TrainingCourse");
            DropTable("dbo.TrainingSession");
            DropTable("dbo.TraineeAttendance");
            DropTable("dbo.SupervisorHistory");
            DropTable("dbo.SupervisorChangeRequest");
            DropTable("dbo.OralExamEnrollment");
            DropTable("dbo.OralExamCommittee");
            DropTable("dbo.OralExamCommitteeMember");
            DropTable("dbo.OathRequest");
            DropTable("dbo.DeferredFee");
            DropTable("dbo.CommitteeMember");
            DropTable("dbo.DiscussionCommittee");
            DropTable("dbo.LegalResearch");
            DropTable("dbo.CommitteeDecision");
        }
    }
}
