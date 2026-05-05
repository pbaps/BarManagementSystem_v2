namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddGraduateNewFields : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.GraduateApplication", "SupervisorId", c => c.Int());
            AddColumn("dbo.GraduateApplication", "MembershipId", c => c.String(maxLength: 50));
            AddColumn("dbo.GraduateApplication", "PracticeStartDate", c => c.DateTime());
            AddColumn("dbo.GraduateApplication", "BankName", c => c.String(maxLength: 100));
            AddColumn("dbo.GraduateApplication", "BankBranch", c => c.String(maxLength: 100));
            AddColumn("dbo.GraduateApplication", "AccountNumber", c => c.String(maxLength: 50));
            AddColumn("dbo.GraduateApplication", "Iban", c => c.String(maxLength: 50));
            CreateIndex("dbo.GraduateApplication", "SupervisorId");
            AddForeignKey("dbo.GraduateApplication", "SupervisorId", "dbo.GraduateApplication", "Id");
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.GraduateApplication", "SupervisorId", "dbo.GraduateApplication");
            DropIndex("dbo.GraduateApplication", new[] { "SupervisorId" });
            DropColumn("dbo.GraduateApplication", "Iban");
            DropColumn("dbo.GraduateApplication", "AccountNumber");
            DropColumn("dbo.GraduateApplication", "BankBranch");
            DropColumn("dbo.GraduateApplication", "BankName");
            DropColumn("dbo.GraduateApplication", "PracticeStartDate");
            DropColumn("dbo.GraduateApplication", "MembershipId");
            DropColumn("dbo.GraduateApplication", "SupervisorId");
        }
    }
}
