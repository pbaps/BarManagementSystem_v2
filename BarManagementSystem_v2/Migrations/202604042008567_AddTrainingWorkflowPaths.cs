namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddTrainingWorkflowPaths : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.GraduateApplication", "SupervisorApprovalPath", c => c.String(maxLength: 500));
            AddColumn("dbo.GraduateApplication", "FinalTrainingFormPath", c => c.String(maxLength: 500));
        }
        
        public override void Down()
        {
            DropColumn("dbo.GraduateApplication", "FinalTrainingFormPath");
            DropColumn("dbo.GraduateApplication", "SupervisorApprovalPath");
        }
    }
}
