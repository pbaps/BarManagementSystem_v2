namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddManualGradesTable : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.ManualGrade",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        TraineeAnswerId = c.Int(nullable: false),
                        GraderId = c.Int(nullable: false),
                        Status = c.String(maxLength: 50),
                        Score = c.Double(),
                        Notes = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Users", t => t.GraderId)
                .ForeignKey("dbo.TraineeAnswers", t => t.TraineeAnswerId)
                .Index(t => t.TraineeAnswerId)
                .Index(t => t.GraderId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.ManualGrade", "TraineeAnswerId", "dbo.TraineeAnswers");
            DropForeignKey("dbo.ManualGrade", "GraderId", "dbo.Users");
            DropIndex("dbo.ManualGrade", new[] { "GraderId" });
            DropIndex("dbo.ManualGrade", new[] { "TraineeAnswerId" });
            DropTable("dbo.ManualGrade");
        }
    }
}
