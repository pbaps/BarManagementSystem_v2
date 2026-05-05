namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddContractSystem : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.ContractExemptionReasons",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Reason = c.String(nullable: false, maxLength: 200),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.ContractTransactions",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        TransactionDate = c.DateTime(nullable: false),
                        LawyerId = c.Int(nullable: false),
                        ContractTypeId = c.Int(nullable: false),
                        FinalFee = c.Decimal(nullable: false, precision: 18, scale: 2),
                        DeclaredValue = c.Decimal(nullable: false, precision: 18, scale: 2),
                        IsExempt = c.Boolean(nullable: false),
                        ExemptionReasonId = c.Int(),
                        Notes = c.String(),
                        CertificationDate = c.DateTime(),
                        EmployeeId = c.Int(nullable: false),
                        ScannedContractPath = c.String(maxLength: 500),
                        Status = c.String(nullable: false, maxLength: 100),
                        PaymentVoucherId = c.Int(),
                        IsActingForSelf = c.Boolean(nullable: false),
                        AgentLegalCapacity = c.String(maxLength: 250),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.ContractTypes", t => t.ContractTypeId)
                .ForeignKey("dbo.Users", t => t.EmployeeId)
                .ForeignKey("dbo.ContractExemptionReasons", t => t.ExemptionReasonId)
                .ForeignKey("dbo.GraduateApplication", t => t.LawyerId)
                .ForeignKey("dbo.PaymentVoucher", t => t.PaymentVoucherId)
                .Index(t => t.LawyerId)
                .Index(t => t.ContractTypeId)
                .Index(t => t.ExemptionReasonId)
                .Index(t => t.EmployeeId)
                .Index(t => t.PaymentVoucherId);
            
            CreateTable(
                "dbo.ContractTypes",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 200),
                        DefaultFee = c.Decimal(nullable: false, precision: 18, scale: 2),
                        IsFixedFee = c.Boolean(nullable: false),
                        Percentage = c.Decimal(nullable: false, precision: 18, scale: 2),
                        CurrencyId = c.Int(nullable: false),
                        LawyerPercentage = c.Decimal(nullable: false, precision: 18, scale: 2),
                        BarSharePercentage = c.Decimal(nullable: false, precision: 18, scale: 2),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Currency", t => t.CurrencyId)
                .Index(t => t.CurrencyId);
            
            CreateTable(
                "dbo.PassportMinors",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ContractTransactionId = c.Int(nullable: false),
                        MinorName = c.String(nullable: false, maxLength: 200),
                        MinorIDNumber = c.String(nullable: false, maxLength: 50),
                        MinorRelationshipId = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.ContractTransactions", t => t.ContractTransactionId)
                .ForeignKey("dbo.MinorRelationships", t => t.MinorRelationshipId)
                .Index(t => t.ContractTransactionId)
                .Index(t => t.MinorRelationshipId);
            
            CreateTable(
                "dbo.MinorRelationships",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 100),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.TransactionParties",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ContractTransactionId = c.Int(nullable: false),
                        PartyType = c.Int(nullable: false),
                        PartyName = c.String(nullable: false, maxLength: 200),
                        PartyIDNumber = c.String(nullable: false, maxLength: 50),
                        ProvinceId = c.Int(nullable: false),
                        PartyRoleId = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.ContractTransactions", t => t.ContractTransactionId)
                .ForeignKey("dbo.PartyRoles", t => t.PartyRoleId)
                .ForeignKey("dbo.Provinces", t => t.ProvinceId)
                .Index(t => t.ContractTransactionId)
                .Index(t => t.ProvinceId)
                .Index(t => t.PartyRoleId);
            
            CreateTable(
                "dbo.PartyRoles",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 100),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.Provinces",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 100),
                    })
                .PrimaryKey(t => t.Id);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.ContractTransactions", "PaymentVoucherId", "dbo.PaymentVoucher");
            DropForeignKey("dbo.TransactionParties", "ProvinceId", "dbo.Provinces");
            DropForeignKey("dbo.TransactionParties", "PartyRoleId", "dbo.PartyRoles");
            DropForeignKey("dbo.TransactionParties", "ContractTransactionId", "dbo.ContractTransactions");
            DropForeignKey("dbo.PassportMinors", "MinorRelationshipId", "dbo.MinorRelationships");
            DropForeignKey("dbo.PassportMinors", "ContractTransactionId", "dbo.ContractTransactions");
            DropForeignKey("dbo.ContractTransactions", "LawyerId", "dbo.GraduateApplication");
            DropForeignKey("dbo.ContractTransactions", "ExemptionReasonId", "dbo.ContractExemptionReasons");
            DropForeignKey("dbo.ContractTransactions", "EmployeeId", "dbo.Users");
            DropForeignKey("dbo.ContractTransactions", "ContractTypeId", "dbo.ContractTypes");
            DropForeignKey("dbo.ContractTypes", "CurrencyId", "dbo.Currency");
            DropIndex("dbo.TransactionParties", new[] { "PartyRoleId" });
            DropIndex("dbo.TransactionParties", new[] { "ProvinceId" });
            DropIndex("dbo.TransactionParties", new[] { "ContractTransactionId" });
            DropIndex("dbo.PassportMinors", new[] { "MinorRelationshipId" });
            DropIndex("dbo.PassportMinors", new[] { "ContractTransactionId" });
            DropIndex("dbo.ContractTypes", new[] { "CurrencyId" });
            DropIndex("dbo.ContractTransactions", new[] { "PaymentVoucherId" });
            DropIndex("dbo.ContractTransactions", new[] { "EmployeeId" });
            DropIndex("dbo.ContractTransactions", new[] { "ExemptionReasonId" });
            DropIndex("dbo.ContractTransactions", new[] { "ContractTypeId" });
            DropIndex("dbo.ContractTransactions", new[] { "LawyerId" });
            DropTable("dbo.Provinces");
            DropTable("dbo.PartyRoles");
            DropTable("dbo.TransactionParties");
            DropTable("dbo.MinorRelationships");
            DropTable("dbo.PassportMinors");
            DropTable("dbo.ContractTypes");
            DropTable("dbo.ContractTransactions");
            DropTable("dbo.ContractExemptionReasons");
        }
    }
}
