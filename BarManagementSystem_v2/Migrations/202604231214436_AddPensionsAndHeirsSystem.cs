namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddPensionsAndHeirsSystem : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.HeirDocuments",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        LawyerHeirId = c.Int(nullable: false),
                        DocumentType = c.String(nullable: false, maxLength: 100),
                        IssueDate = c.DateTime(),
                        ExpiryDate = c.DateTime(),
                        Status = c.String(maxLength: 50),
                        DocumentUrl = c.String(maxLength: 500),
                        Notes = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.LawyerHeirs", t => t.LawyerHeirId)
                .Index(t => t.LawyerHeirId);
            
            CreateTable(
                "dbo.PensionCases",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        PensionType = c.String(maxLength: 50),
                        CalculatedPracticeYears = c.Int(nullable: false),
                        HasMedicalCommissionReport = c.Boolean(nullable: false),
                        MedicalReportUrl = c.String(maxLength: 500),
                        BaseCalculatedAmount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        FinalApprovedAmount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        IsCouncilException = c.Boolean(nullable: false),
                        CouncilExceptionNotes = c.String(),
                        ApprovalDate = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.GraduateApplicationId);
            
            CreateTable(
                "dbo.PensionSettings",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        NormalRetirementMinAge = c.Int(nullable: false),
                        NormalRetirementMinYears = c.Int(nullable: false),
                        MedicalRetirementMinAge = c.Int(nullable: false),
                        MedicalRetirementMinYears = c.Int(nullable: false),
                        DeceasedRetirementMinYears = c.Int(nullable: false),
                        PensionAmountPerYear = c.Decimal(nullable: false, precision: 18, scale: 2),
                        ActiveZamalhAmount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        GlobalEmergencyDiscountRate = c.Decimal(nullable: false, precision: 18, scale: 2),
                        EmergencyNotes = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            AddColumn("dbo.LawyerHeirs", "PaymentStatus", c => c.String(maxLength: 50));
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.PensionCases", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.HeirDocuments", "LawyerHeirId", "dbo.LawyerHeirs");
            DropIndex("dbo.PensionCases", new[] { "GraduateApplicationId" });
            DropIndex("dbo.HeirDocuments", new[] { "LawyerHeirId" });
            DropColumn("dbo.LawyerHeirs", "PaymentStatus");
            DropTable("dbo.PensionSettings");
            DropTable("dbo.PensionCases");
            DropTable("dbo.HeirDocuments");
        }
    }
}
