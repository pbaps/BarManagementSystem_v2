namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddExpenseSystem : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.ExpenseVoucherDetails",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ExpenseVoucherId = c.Int(nullable: false),
                        AccountId = c.Int(nullable: false),
                        Amount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Description = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Account", t => t.AccountId)
                .ForeignKey("dbo.ExpenseVouchers", t => t.ExpenseVoucherId)
                .Index(t => t.ExpenseVoucherId)
                .Index(t => t.AccountId);
            
            CreateTable(
                "dbo.ExpenseVouchers",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        VoucherNumber = c.String(),
                        VoucherDate = c.DateTime(nullable: false),
                        BeneficiaryName = c.String(nullable: false),
                        PaymentMethod = c.String(nullable: false),
                        ReferenceNumber = c.String(),
                        PaymentAccountId = c.Int(nullable: false),
                        TotalAmount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Notes = c.String(),
                        IsPosted = c.Boolean(nullable: false),
                        JournalEntryId = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.JournalEntry", t => t.JournalEntryId)
                .ForeignKey("dbo.Account", t => t.PaymentAccountId)
                .Index(t => t.PaymentAccountId)
                .Index(t => t.JournalEntryId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.ExpenseVouchers", "PaymentAccountId", "dbo.Account");
            DropForeignKey("dbo.ExpenseVouchers", "JournalEntryId", "dbo.JournalEntry");
            DropForeignKey("dbo.ExpenseVoucherDetails", "ExpenseVoucherId", "dbo.ExpenseVouchers");
            DropForeignKey("dbo.ExpenseVoucherDetails", "AccountId", "dbo.Account");
            DropIndex("dbo.ExpenseVouchers", new[] { "JournalEntryId" });
            DropIndex("dbo.ExpenseVouchers", new[] { "PaymentAccountId" });
            DropIndex("dbo.ExpenseVoucherDetails", new[] { "AccountId" });
            DropIndex("dbo.ExpenseVoucherDetails", new[] { "ExpenseVoucherId" });
            DropTable("dbo.ExpenseVouchers");
            DropTable("dbo.ExpenseVoucherDetails");
        }
    }
}
