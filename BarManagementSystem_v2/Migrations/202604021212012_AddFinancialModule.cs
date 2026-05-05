namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddFinancialModule : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Account",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Code = c.String(nullable: false, maxLength: 50),
                        Name = c.String(nullable: false, maxLength: 200),
                        ParentAccountId = c.Int(),
                        IsTransactional = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Account", t => t.ParentAccountId)
                .Index(t => t.ParentAccountId);
            
            CreateTable(
                "dbo.BankAccount",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        BankName = c.String(nullable: false, maxLength: 100),
                        AccountName = c.String(nullable: false, maxLength: 100),
                        AccountNumber = c.String(nullable: false, maxLength: 50),
                        Iban = c.String(maxLength: 50),
                        RelatedAccountId = c.Int(),
                        IsActive = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Account", t => t.RelatedAccountId)
                .Index(t => t.RelatedAccountId);
            
            CreateTable(
                "dbo.FeeType",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 150),
                        DefaultAmount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        BankAccountId = c.Int(nullable: false),
                        RevenueAccountId = c.Int(),
                        IsActive = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.BankAccount", t => t.BankAccountId)
                .ForeignKey("dbo.Account", t => t.RevenueAccountId)
                .Index(t => t.BankAccountId)
                .Index(t => t.RevenueAccountId);
            
            CreateTable(
                "dbo.JournalEntry",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EntryNumber = c.String(nullable: false, maxLength: 50),
                        EntryDate = c.DateTime(nullable: false),
                        Description = c.String(nullable: false),
                        TotalDebit = c.Decimal(nullable: false, precision: 18, scale: 2),
                        TotalCredit = c.Decimal(nullable: false, precision: 18, scale: 2),
                        SourceModule = c.String(maxLength: 50),
                        SourceId = c.Int(),
                        PostedDate = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.JournalEntryDetail",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        JournalEntryId = c.Int(nullable: false),
                        AccountId = c.Int(nullable: false),
                        Debit = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Credit = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Description = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Account", t => t.AccountId)
                .ForeignKey("dbo.JournalEntry", t => t.JournalEntryId)
                .Index(t => t.JournalEntryId)
                .Index(t => t.AccountId);
            
            CreateTable(
                "dbo.PaymentVoucher",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(),
                        CheckNumber = c.String(maxLength: 100),
                        TotalAmount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        IssueDate = c.DateTime(nullable: false),
                        PaymentMethod = c.String(nullable: false, maxLength: 50),
                        Status = c.String(nullable: false, maxLength: 50),
                        IssuedByUserId = c.Int(nullable: false),
                        IssuedByUserName = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.GraduateApplicationId);
            
            CreateTable(
                "dbo.Receipt",
                c => new
                    {
                        Id = c.Int(nullable: false),
                        Year = c.Int(nullable: false),
                        SequenceNumber = c.Int(nullable: false),
                        BankPaymentDate = c.DateTime(nullable: false),
                        BankReceiptNumber = c.String(maxLength: 100),
                        CreationDate = c.DateTime(nullable: false),
                        IssuedByUserId = c.Int(nullable: false),
                        IssuedByUserName = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.PaymentVoucher", t => t.Id)
                .Index(t => t.Id);
            
            CreateTable(
                "dbo.VoucherDetail",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        PaymentVoucherId = c.Int(nullable: false),
                        FeeTypeId = c.Int(nullable: false),
                        BankAccountId = c.Int(nullable: false),
                        Amount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Description = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.BankAccount", t => t.BankAccountId)
                .ForeignKey("dbo.FeeType", t => t.FeeTypeId)
                .ForeignKey("dbo.PaymentVoucher", t => t.PaymentVoucherId)
                .Index(t => t.PaymentVoucherId)
                .Index(t => t.FeeTypeId)
                .Index(t => t.BankAccountId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.VoucherDetail", "PaymentVoucherId", "dbo.PaymentVoucher");
            DropForeignKey("dbo.VoucherDetail", "FeeTypeId", "dbo.FeeType");
            DropForeignKey("dbo.VoucherDetail", "BankAccountId", "dbo.BankAccount");
            DropForeignKey("dbo.Receipt", "Id", "dbo.PaymentVoucher");
            DropForeignKey("dbo.PaymentVoucher", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.JournalEntryDetail", "JournalEntryId", "dbo.JournalEntry");
            DropForeignKey("dbo.JournalEntryDetail", "AccountId", "dbo.Account");
            DropForeignKey("dbo.FeeType", "RevenueAccountId", "dbo.Account");
            DropForeignKey("dbo.FeeType", "BankAccountId", "dbo.BankAccount");
            DropForeignKey("dbo.BankAccount", "RelatedAccountId", "dbo.Account");
            DropForeignKey("dbo.Account", "ParentAccountId", "dbo.Account");
            DropIndex("dbo.VoucherDetail", new[] { "BankAccountId" });
            DropIndex("dbo.VoucherDetail", new[] { "FeeTypeId" });
            DropIndex("dbo.VoucherDetail", new[] { "PaymentVoucherId" });
            DropIndex("dbo.Receipt", new[] { "Id" });
            DropIndex("dbo.PaymentVoucher", new[] { "GraduateApplicationId" });
            DropIndex("dbo.JournalEntryDetail", new[] { "AccountId" });
            DropIndex("dbo.JournalEntryDetail", new[] { "JournalEntryId" });
            DropIndex("dbo.FeeType", new[] { "RevenueAccountId" });
            DropIndex("dbo.FeeType", new[] { "BankAccountId" });
            DropIndex("dbo.BankAccount", new[] { "RelatedAccountId" });
            DropIndex("dbo.Account", new[] { "ParentAccountId" });
            DropTable("dbo.VoucherDetail");
            DropTable("dbo.Receipt");
            DropTable("dbo.PaymentVoucher");
            DropTable("dbo.JournalEntryDetail");
            DropTable("dbo.JournalEntry");
            DropTable("dbo.FeeType");
            DropTable("dbo.BankAccount");
            DropTable("dbo.Account");
        }
    }
}
