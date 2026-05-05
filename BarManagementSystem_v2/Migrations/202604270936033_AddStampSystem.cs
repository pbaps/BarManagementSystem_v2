namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddStampSystem : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.StampBook",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        StartSerial = c.Long(nullable: false),
                        EndSerial = c.Long(nullable: false),
                        Quantity = c.Int(nullable: false),
                        ValuePerStamp = c.Decimal(nullable: false, precision: 18, scale: 2),
                        CouncilDecisionRef = c.String(),
                        DateAdded = c.DateTime(nullable: false),
                        Status = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.StampContractor",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(),
                        Phone = c.String(),
                        NationalId = c.String(),
                        Governorate = c.String(),
                        Location = c.String(),
                        IsActive = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.Stamp",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        StampBookId = c.Int(nullable: false),
                        SerialNumber = c.Long(nullable: false),
                        Value = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Status = c.String(),
                        ContractorId = c.Int(),
                        SoldToLawyerId = c.Int(),
                        DateSold = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.StampBook", t => t.StampBookId)
                .Index(t => t.StampBookId);
            
            CreateTable(
                "dbo.StampSales",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        StampId = c.Int(nullable: false),
                        ContractorId = c.Int(nullable: false),
                        SaleDate = c.DateTime(nullable: false),
                        GraduateApplicationId = c.Int(),
                        LawyerMembershipId = c.String(nullable: false),
                        LawyerName = c.String(nullable: false),
                        LawyerBankName = c.String(maxLength: 100),
                        LawyerBankBranch = c.String(maxLength: 100),
                        LawyerAccountNumber = c.String(maxLength: 50),
                        LawyerIban = c.String(maxLength: 50),
                        StampValue = c.Decimal(nullable: false, precision: 18, scale: 2),
                        AmountToLawyer = c.Decimal(nullable: false, precision: 18, scale: 2),
                        AmountToBar = c.Decimal(nullable: false, precision: 18, scale: 2),
                        IsPaidToLawyer = c.Boolean(nullable: false),
                        BankSendDate = c.DateTime(),
                        IsOnHold = c.Boolean(nullable: false),
                        HoldReason = c.String(maxLength: 500),
                        RecordedByUserId = c.String(nullable: false),
                        RecordedByUserName = c.String(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.StampContractor", t => t.ContractorId)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .ForeignKey("dbo.Stamp", t => t.StampId)
                .Index(t => t.StampId, unique: true, name: "IX_StampSale_StampId")
                .Index(t => t.ContractorId)
                .Index(t => t.GraduateApplicationId);
            
            AddColumn("dbo.FeeType", "LawyerPercentage", c => c.Decimal(nullable: false, precision: 18, scale: 2));
            AddColumn("dbo.FeeType", "BarSharePercentage", c => c.Decimal(nullable: false, precision: 18, scale: 2));
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.StampSales", "StampId", "dbo.Stamp");
            DropForeignKey("dbo.StampSales", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.StampSales", "ContractorId", "dbo.StampContractor");
            DropForeignKey("dbo.Stamp", "StampBookId", "dbo.StampBook");
            DropIndex("dbo.StampSales", new[] { "GraduateApplicationId" });
            DropIndex("dbo.StampSales", new[] { "ContractorId" });
            DropIndex("dbo.StampSales", "IX_StampSale_StampId");
            DropIndex("dbo.Stamp", new[] { "StampBookId" });
            DropColumn("dbo.FeeType", "BarSharePercentage");
            DropColumn("dbo.FeeType", "LawyerPercentage");
            DropTable("dbo.StampSales");
            DropTable("dbo.Stamp");
            DropTable("dbo.StampContractor");
            DropTable("dbo.StampBook");
        }
    }
}
