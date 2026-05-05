namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddNotesToExamApp : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.ExamApplications", "Notes", c => c.String());
        }
        
        public override void Down()
        {
            DropColumn("dbo.ExamApplications", "Notes");
        }
    }
}
