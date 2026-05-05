namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddPensionsSystem : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.BenefitRequests",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        BenefitTypeId = c.Int(nullable: false),
                        RequestDate = c.DateTime(nullable: false),
                        ApprovedAmount = c.Decimal(precision: 18, scale: 2),
                        Status = c.String(maxLength: 50),
                        CouncilDecisionNotes = c.String(),
                        DecisionDate = c.DateTime(),
                        AttachedDocumentsUrl = c.String(maxLength: 500),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.BenefitTypes", t => t.BenefitTypeId)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.GraduateApplicationId)
                .Index(t => t.BenefitTypeId);
            
            CreateTable(
                "dbo.BenefitTypes",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 100),
                        Description = c.String(),
                        IsRecurring = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.LawyerHeirs",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        HeirName = c.String(nullable: false, maxLength: 200),
                        NationalId = c.String(maxLength: 50),
                        KinshipRelation = c.String(nullable: false, maxLength: 50),
                        BenefitPercentage = c.Double(),
                        IsActive = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.GraduateApplicationId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.LawyerHeirs", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.BenefitRequests", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.BenefitRequests", "BenefitTypeId", "dbo.BenefitTypes");
            DropIndex("dbo.LawyerHeirs", new[] { "GraduateApplicationId" });
            DropIndex("dbo.BenefitRequests", new[] { "BenefitTypeId" });
            DropIndex("dbo.BenefitRequests", new[] { "GraduateApplicationId" });
            DropTable("dbo.LawyerHeirs");
            DropTable("dbo.BenefitTypes");
            DropTable("dbo.BenefitRequests");
        }
    }
}
