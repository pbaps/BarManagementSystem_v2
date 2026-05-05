namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddContractSystemupdate : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.ContractTypes", "LawyerAmount", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            AddColumn("dbo.ContractTypes", "BarAmount", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            AlterColumn("dbo.ContractTypes", "Percentage", c => c.Decimal(precision: 18, scale: 2));
            DropColumn("dbo.ContractTypes", "LawyerPercentage");
            DropColumn("dbo.ContractTypes", "BarSharePercentage");
        }
        
        public override void Down()
        {
            AddColumn("dbo.ContractTypes", "BarSharePercentage", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            AddColumn("dbo.ContractTypes", "LawyerPercentage", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            AlterColumn("dbo.ContractTypes", "Percentage", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            DropColumn("dbo.ContractTypes", "BarAmount");
            DropColumn("dbo.ContractTypes", "LawyerAmount");
        }
    }
}
