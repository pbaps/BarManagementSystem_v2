namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddCouncilAndCommitteeTables : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.AgendaAttachments",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        AgendaItemId = c.Int(nullable: false),
                        FileName = c.String(),
                        FilePath = c.String(),
                        UploadedBy = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.AgendaItems", t => t.AgendaItemId)
                .Index(t => t.AgendaItemId);
            
            CreateTable(
                "dbo.AgendaItems",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CouncilSessionId = c.Int(),
                        RequestType = c.String(),
                        Source = c.String(),
                        Title = c.String(),
                        Description = c.String(),
                        RequesterLawyerId = c.Int(),
                        CreatedByUserId = c.String(),
                        IsApprovedForAgenda = c.Boolean(nullable: false),
                        AssignedEmployeeId = c.String(),
                        EmployeeStudyNotes = c.String(),
                        CouncilDecisionType = c.String(),
                        DecisionText = c.String(),
                        DecisionFilePath = c.String(),
                        IsVisibleToRequester = c.Boolean(nullable: false),
                        ExecutionStatus = c.String(),
                        EmployeeExecutionNotes = c.String(),
                        AssignedForExecutionUserId = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.CouncilSessions", t => t.CouncilSessionId)
                .Index(t => t.CouncilSessionId);
            
            CreateTable(
                "dbo.CouncilSessions",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        SessionNumber = c.Int(nullable: false),
                        Year = c.Int(nullable: false),
                        SessionDate = c.DateTime(nullable: false),
                        Location = c.String(),
                        SignedMinutesPath = c.String(),
                        IsFinalized = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.SessionAttendances",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CouncilSessionId = c.Int(nullable: false),
                        MemberName = c.String(),
                        IsPresent = c.Boolean(nullable: false),
                        Notes = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.CouncilSessions", t => t.CouncilSessionId)
                .Index(t => t.CouncilSessionId);
            
            CreateTable(
                "dbo.CaseDocuments",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CommitteeCaseId = c.Int(nullable: false),
                        Description = c.String(),
                        FilePath = c.String(),
                        UploadDate = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.CommitteeCases", t => t.CommitteeCaseId)
                .Index(t => t.CommitteeCaseId);
            
            CreateTable(
                "dbo.CommitteeCases",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CommitteeId = c.Int(nullable: false),
                        CaseNumber = c.String(),
                        Subject = c.String(nullable: false),
                        SourceType = c.String(),
                        ComplainantName = c.String(),
                        TargetLawyerId = c.Int(),
                        Status = c.String(),
                        FinalRecommendation = c.String(),
                        CouncilDecisionNotes = c.String(),
                        CreatedDate = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Committees", t => t.CommitteeId)
                .Index(t => t.CommitteeId);
            
            CreateTable(
                "dbo.Committees",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false),
                        Description = c.String(),
                        IsActive = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.CommitteeMeetings",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CommitteeId = c.Int(nullable: false),
                        MeetingDate = c.DateTime(nullable: false),
                        Location = c.String(),
                        MinutesText = c.String(),
                        MinutesFilePath = c.String(),
                        IsCompleted = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Committees", t => t.CommitteeId)
                .Index(t => t.CommitteeId);
            
            CreateTable(
                "dbo.CommitteePanelMembers",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CommitteeId = c.Int(nullable: false),
                        LawyerId = c.Int(),
                        EmployeeUserId = c.String(),
                        Role = c.String(nullable: false),
                        JoinDate = c.DateTime(nullable: false),
                        IsActive = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Committees", t => t.CommitteeId)
                .Index(t => t.CommitteeId);
            
            CreateTable(
                "dbo.CaseSessions",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CommitteeCaseId = c.Int(nullable: false),
                        SessionDate = c.DateTime(nullable: false),
                        Title = c.String(),
                        Minutes = c.String(),
                        InterimDecision = c.String(),
                        IsCompleted = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.CommitteeCases", t => t.CommitteeCaseId)
                .Index(t => t.CommitteeCaseId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.CaseDocuments", "CommitteeCaseId", "dbo.CommitteeCases");
            DropForeignKey("dbo.CaseSessions", "CommitteeCaseId", "dbo.CommitteeCases");
            DropForeignKey("dbo.CommitteeCases", "CommitteeId", "dbo.Committees");
            DropForeignKey("dbo.CommitteePanelMembers", "CommitteeId", "dbo.Committees");
            DropForeignKey("dbo.CommitteeMeetings", "CommitteeId", "dbo.Committees");
            DropForeignKey("dbo.AgendaAttachments", "AgendaItemId", "dbo.AgendaItems");
            DropForeignKey("dbo.AgendaItems", "CouncilSessionId", "dbo.CouncilSessions");
            DropForeignKey("dbo.SessionAttendances", "CouncilSessionId", "dbo.CouncilSessions");
            DropIndex("dbo.CaseSessions", new[] { "CommitteeCaseId" });
            DropIndex("dbo.CommitteePanelMembers", new[] { "CommitteeId" });
            DropIndex("dbo.CommitteeMeetings", new[] { "CommitteeId" });
            DropIndex("dbo.CommitteeCases", new[] { "CommitteeId" });
            DropIndex("dbo.CaseDocuments", new[] { "CommitteeCaseId" });
            DropIndex("dbo.SessionAttendances", new[] { "CouncilSessionId" });
            DropIndex("dbo.AgendaItems", new[] { "CouncilSessionId" });
            DropIndex("dbo.AgendaAttachments", new[] { "AgendaItemId" });
            DropTable("dbo.CaseSessions");
            DropTable("dbo.CommitteePanelMembers");
            DropTable("dbo.CommitteeMeetings");
            DropTable("dbo.Committees");
            DropTable("dbo.CommitteeCases");
            DropTable("dbo.CaseDocuments");
            DropTable("dbo.SessionAttendances");
            DropTable("dbo.CouncilSessions");
            DropTable("dbo.AgendaItems");
            DropTable("dbo.AgendaAttachments");
        }
    }
}
