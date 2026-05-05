namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddPensions : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.GraduateApplication", "DeathDate", c => c.DateTime());
            AddColumn("dbo.GraduateApplication", "DeathNotes", c => c.String());
            AddColumn("dbo.GraduateApplication", "StopFutureBilling", c => c.Boolean(nullable: false));
            AddColumn("dbo.PaymentVoucher", "Notes", c => c.String());
        }
        
        public override void Down()
        {
            DropColumn("dbo.PaymentVoucher", "Notes");
            DropColumn("dbo.GraduateApplication", "StopFutureBilling");
            DropColumn("dbo.GraduateApplication", "DeathNotes");
            DropColumn("dbo.GraduateApplication", "DeathDate");
        }
    }
}
