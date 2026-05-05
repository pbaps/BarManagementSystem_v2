namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddJournalReferenceNumber : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.JournalEntry", "ReferenceNumber", c => c.String(maxLength: 100));
        }
        
        public override void Down()
        {
            DropColumn("dbo.JournalEntry", "ReferenceNumber");
        }
    }
}
