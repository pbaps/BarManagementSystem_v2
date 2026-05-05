namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class DynamicBilling : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.ContractTransactions", "LawyerShareAmount", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            AddColumn("dbo.ContractTransactions", "BarShareAmount", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            AddColumn("dbo.ContractTypes", "BaseFee", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            AddColumn("dbo.ContractTypes", "HasRelativeFee", c => c.Boolean(nullable: false));
            AddColumn("dbo.ContractTypes", "RelativeFeePercentage", c => c.Decimal(precision: 18, scale: 2));
            AddColumn("dbo.ContractTypes", "IsPercentageSplit", c => c.Boolean(nullable: false));
            AddColumn("dbo.ContractTypes", "LawyerPercentage", c => c.Decimal(precision: 18, scale: 2));
            AddColumn("dbo.ContractTypes", "BarPercentage", c => c.Decimal(precision: 18, scale: 2));
            AlterColumn("dbo.ContractTypes", "LawyerAmount", c => c.Decimal(precision: 18, scale: 2));
            AlterColumn("dbo.ContractTypes", "BarAmount", c => c.Decimal(precision: 18, scale: 2));
            DropColumn("dbo.ContractTypes", "DefaultFee");
            DropColumn("dbo.ContractTypes", "IsFixedFee");
            DropColumn("dbo.ContractTypes", "Percentage");
        }
        
        public override void Down()
        {
            AddColumn("dbo.ContractTypes", "Percentage", c => c.Decimal(precision: 18, scale: 2));
            AddColumn("dbo.ContractTypes", "IsFixedFee", c => c.Boolean(nullable: false));
            AddColumn("dbo.ContractTypes", "DefaultFee", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            AlterColumn("dbo.ContractTypes", "BarAmount", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            AlterColumn("dbo.ContractTypes", "LawyerAmount", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            DropColumn("dbo.ContractTypes", "BarPercentage");
            DropColumn("dbo.ContractTypes", "LawyerPercentage");
            DropColumn("dbo.ContractTypes", "IsPercentageSplit");
            DropColumn("dbo.ContractTypes", "RelativeFeePercentage");
            DropColumn("dbo.ContractTypes", "HasRelativeFee");
            DropColumn("dbo.ContractTypes", "BaseFee");
            DropColumn("dbo.ContractTransactions", "BarShareAmount");
            DropColumn("dbo.ContractTransactions", "LawyerShareAmount");
        }
    }
}
