namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddOfficeFields : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.GraduateApplication", "TrainingEndDate", c => c.DateTime());
            AddColumn("dbo.GraduateApplication", "OfficeName", c => c.String(maxLength: 200));
            AddColumn("dbo.GraduateApplication", "OfficeCity", c => c.String(maxLength: 100));
            AddColumn("dbo.GraduateApplication", "OfficeStreet", c => c.String(maxLength: 200));
            AddColumn("dbo.GraduateApplication", "OfficePhone", c => c.String(maxLength: 50));
            AddColumn("dbo.GraduateApplication", "OfficeMobile", c => c.String(maxLength: 50));
        }
        
        public override void Down()
        {
            DropColumn("dbo.GraduateApplication", "OfficeMobile");
            DropColumn("dbo.GraduateApplication", "OfficePhone");
            DropColumn("dbo.GraduateApplication", "OfficeStreet");
            DropColumn("dbo.GraduateApplication", "OfficeCity");
            DropColumn("dbo.GraduateApplication", "OfficeName");
            DropColumn("dbo.GraduateApplication", "TrainingEndDate");
        }
    }
}
