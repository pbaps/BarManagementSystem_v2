namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AttachmentType : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.AttachmentType", "IsRequired", c => c.Boolean(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.AttachmentType", "IsRequired");
        }
    }
}
