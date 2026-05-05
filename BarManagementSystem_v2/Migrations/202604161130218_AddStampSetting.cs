namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddStampSetting : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.SystemSettings", "IsStampEnabled", c => c.Boolean(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.SystemSettings", "IsStampEnabled");
        }
    }
}
