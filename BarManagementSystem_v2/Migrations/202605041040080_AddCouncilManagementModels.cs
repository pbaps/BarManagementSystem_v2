namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddCouncilManagementModels : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.CouncilRequest",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ApplicantId = c.Int(nullable: false),
                        RequestType = c.String(nullable: false, maxLength: 100),
                        Subject = c.String(nullable: false, maxLength: 255),
                        Content = c.String(nullable: false),
                        RequestDate = c.DateTime(nullable: false),
                        AttachmentPath = c.String(maxLength: 500),
                        Status = c.String(nullable: false, maxLength: 50),
                        SecretaryNotes = c.String(),
                        CouncilDecision = c.String(),
                        DecisionDate = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.ApplicantId)
                .Index(t => t.ApplicantId);
            
            CreateIndex("dbo.AgendaItems", "RequesterLawyerId");
            AddForeignKey("dbo.AgendaItems", "RequesterLawyerId", "dbo.GraduateApplication", "Id");
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.CouncilRequest", "ApplicantId", "dbo.GraduateApplication");
            DropForeignKey("dbo.AgendaItems", "RequesterLawyerId", "dbo.GraduateApplication");
            DropIndex("dbo.CouncilRequest", new[] { "ApplicantId" });
            DropIndex("dbo.AgendaItems", new[] { "RequesterLawyerId" });
            DropTable("dbo.CouncilRequest");
        }
    }
}
