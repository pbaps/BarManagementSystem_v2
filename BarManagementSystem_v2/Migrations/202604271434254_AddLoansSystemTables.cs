namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddLoansSystemTables : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Guarantors",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        LoanApplicationId = c.Int(nullable: false),
                        GuarantorType = c.String(nullable: false, maxLength: 20),
                        LawyerGuarantorId = c.Int(),
                        IsOverride = c.Boolean(nullable: false),
                        ExternalName = c.String(),
                        ExternalIdNumber = c.String(),
                        JobTitle = c.String(),
                        Workplace = c.String(),
                        WorkplaceEmployeeId = c.String(),
                        NetSalary = c.Decimal(precision: 18, scale: 2),
                        BankName = c.String(),
                        BankAccountNumber = c.String(),
                        GuarantorFormScannedPath = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.LawyerGuarantorId)
                .ForeignKey("dbo.LoanApplications", t => t.LoanApplicationId)
                .Index(t => t.LoanApplicationId)
                .Index(t => t.LawyerGuarantorId);
            
            CreateTable(
                "dbo.LoanApplications",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        LawyerId = c.Int(nullable: false),
                        LoanTypeId = c.Int(nullable: false),
                        Amount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        InstallmentCount = c.Int(nullable: false),
                        ApplicationDate = c.DateTime(nullable: false),
                        StartDate = c.DateTime(nullable: false),
                        Notes = c.String(),
                        Status = c.String(maxLength: 50),
                        IsDisbursed = c.Boolean(nullable: false),
                        DisbursementDate = c.DateTime(),
                        ApplicationFormPath = c.String(),
                        CouncilApprovalPath = c.String(),
                        MainPromissoryNotePath = c.String(),
                        DebtBondPath = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.LawyerId)
                .ForeignKey("dbo.LoanTypes", t => t.LoanTypeId)
                .Index(t => t.LawyerId)
                .Index(t => t.LoanTypeId);
            
            CreateTable(
                "dbo.LoanInstallments",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        LoanApplicationId = c.Int(nullable: false),
                        InstallmentNumber = c.Int(nullable: false),
                        DueDate = c.DateTime(nullable: false),
                        Amount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        IsPaid = c.Boolean(nullable: false),
                        Status = c.String(maxLength: 50),
                        PaymentVoucherId = c.Int(),
                        ReceiptId = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.LoanApplications", t => t.LoanApplicationId)
                .ForeignKey("dbo.PaymentVoucher", t => t.PaymentVoucherId)
                .ForeignKey("dbo.Receipt", t => t.ReceiptId)
                .Index(t => t.LoanApplicationId)
                .Index(t => t.PaymentVoucherId)
                .Index(t => t.ReceiptId);
            
            CreateTable(
                "dbo.LoanTypes",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 100),
                        MaxAmount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        MaxInstallments = c.Int(nullable: false),
                        BankAccountForRepaymentId = c.Int(),
                        IsActive = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.BankAccount", t => t.BankAccountForRepaymentId)
                .Index(t => t.BankAccountForRepaymentId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.LoanApplications", "LoanTypeId", "dbo.LoanTypes");
            DropForeignKey("dbo.LoanTypes", "BankAccountForRepaymentId", "dbo.BankAccount");
            DropForeignKey("dbo.LoanApplications", "LawyerId", "dbo.GraduateApplication");
            DropForeignKey("dbo.LoanInstallments", "ReceiptId", "dbo.Receipt");
            DropForeignKey("dbo.LoanInstallments", "PaymentVoucherId", "dbo.PaymentVoucher");
            DropForeignKey("dbo.LoanInstallments", "LoanApplicationId", "dbo.LoanApplications");
            DropForeignKey("dbo.Guarantors", "LoanApplicationId", "dbo.LoanApplications");
            DropForeignKey("dbo.Guarantors", "LawyerGuarantorId", "dbo.GraduateApplication");
            DropIndex("dbo.LoanTypes", new[] { "BankAccountForRepaymentId" });
            DropIndex("dbo.LoanInstallments", new[] { "ReceiptId" });
            DropIndex("dbo.LoanInstallments", new[] { "PaymentVoucherId" });
            DropIndex("dbo.LoanInstallments", new[] { "LoanApplicationId" });
            DropIndex("dbo.LoanApplications", new[] { "LoanTypeId" });
            DropIndex("dbo.LoanApplications", new[] { "LawyerId" });
            DropIndex("dbo.Guarantors", new[] { "LawyerGuarantorId" });
            DropIndex("dbo.Guarantors", new[] { "LoanApplicationId" });
            DropTable("dbo.LoanTypes");
            DropTable("dbo.LoanInstallments");
            DropTable("dbo.LoanApplications");
            DropTable("dbo.Guarantors");
        }
    }
}
