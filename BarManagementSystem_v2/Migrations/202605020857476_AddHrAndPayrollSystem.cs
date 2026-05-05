namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddHrAndPayrollSystem : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.HR_AllowanceTypes",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false),
                        IsSubjectToAnnualIncrement = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.HR_AttendanceRecords",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        Date = c.DateTime(nullable: false),
                        CheckInTime = c.Time(precision: 7),
                        CheckOutTime = c.Time(precision: 7),
                        Latitude = c.Double(),
                        Longitude = c.Double(),
                        Status = c.String(),
                        Notes = c.String(),
                        RegisteredBy = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.HR_Employees", t => t.EmployeeId)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.HR_Employees",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        FullName = c.String(nullable: false, maxLength: 150),
                        NationalId = c.String(nullable: false, maxLength: 20),
                        PhotoPath = c.String(),
                        DateOfBirth = c.DateTime(),
                        JoinDate = c.DateTime(nullable: false),
                        Department = c.String(),
                        Branch = c.String(),
                        Status = c.String(nullable: false),
                        BasicSalary = c.Decimal(nullable: false, precision: 18, scale: 2),
                        AccountType = c.String(),
                        BankName = c.String(),
                        BankBranch = c.String(),
                        AccountNumber = c.String(),
                        IBAN = c.String(),
                        AnnualIncrementPercentage = c.Decimal(nullable: false, precision: 18, scale: 2),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.HR_EmployeeAllowances",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        AllowanceTypeId = c.Int(nullable: false),
                        Amount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Notes = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.HR_AllowanceTypes", t => t.AllowanceTypeId)
                .ForeignKey("dbo.HR_Employees", t => t.EmployeeId)
                .Index(t => t.EmployeeId)
                .Index(t => t.AllowanceTypeId);
            
            CreateTable(
                "dbo.HR_EmployeeDeductions",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        DeductionName = c.String(nullable: false),
                        Amount = c.Decimal(nullable: false, precision: 18, scale: 2),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.HR_Employees", t => t.EmployeeId)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.HR_EmployeeJobTitles",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        TitleName = c.String(nullable: false),
                        IsPrimary = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.HR_Employees", t => t.EmployeeId)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.HR_EmployeeQualifications",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        Degree = c.String(nullable: false),
                        Major = c.String(nullable: false),
                        University = c.String(nullable: false),
                        AttachmentPath = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.HR_Employees", t => t.EmployeeId)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.HR_EmployeeAdvances",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        RequestDate = c.DateTime(nullable: false),
                        TotalAmount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        MonthlyInstallment = c.Decimal(nullable: false, precision: 18, scale: 2),
                        RemainingBalance = c.Decimal(nullable: false, precision: 18, scale: 2),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.HR_Employees", t => t.EmployeeId)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.HR_PayrollDetails",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        PayrollId = c.Int(nullable: false),
                        EmployeeId = c.Int(nullable: false),
                        BasicSalary = c.Decimal(nullable: false, precision: 18, scale: 2),
                        TotalAllowances = c.Decimal(nullable: false, precision: 18, scale: 2),
                        AbsenceDeduction = c.Decimal(nullable: false, precision: 18, scale: 2),
                        FixedDeductions = c.Decimal(nullable: false, precision: 18, scale: 2),
                        AdvanceInstallmentDeduction = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Notes = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.HR_Employees", t => t.EmployeeId)
                .ForeignKey("dbo.HR_Payrolls", t => t.PayrollId)
                .Index(t => t.PayrollId)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.HR_Payrolls",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Year = c.Int(nullable: false),
                        Month = c.Int(nullable: false),
                        GeneratedDate = c.DateTime(nullable: false),
                        TotalGrossPay = c.Decimal(nullable: false, precision: 18, scale: 2),
                        TotalDeductions = c.Decimal(nullable: false, precision: 18, scale: 2),
                        TotalNetPay = c.Decimal(nullable: false, precision: 18, scale: 2),
                        IsApproved = c.Boolean(nullable: false),
                        JournalEntryId = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.JournalEntry", t => t.JournalEntryId)
                .Index(t => t.JournalEntryId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.HR_Payrolls", "JournalEntryId", "dbo.JournalEntry");
            DropForeignKey("dbo.HR_PayrollDetails", "PayrollId", "dbo.HR_Payrolls");
            DropForeignKey("dbo.HR_PayrollDetails", "EmployeeId", "dbo.HR_Employees");
            DropForeignKey("dbo.HR_EmployeeAdvances", "EmployeeId", "dbo.HR_Employees");
            DropForeignKey("dbo.HR_AttendanceRecords", "EmployeeId", "dbo.HR_Employees");
            DropForeignKey("dbo.HR_EmployeeQualifications", "EmployeeId", "dbo.HR_Employees");
            DropForeignKey("dbo.HR_EmployeeJobTitles", "EmployeeId", "dbo.HR_Employees");
            DropForeignKey("dbo.HR_EmployeeDeductions", "EmployeeId", "dbo.HR_Employees");
            DropForeignKey("dbo.HR_EmployeeAllowances", "EmployeeId", "dbo.HR_Employees");
            DropForeignKey("dbo.HR_EmployeeAllowances", "AllowanceTypeId", "dbo.HR_AllowanceTypes");
            DropIndex("dbo.HR_Payrolls", new[] { "JournalEntryId" });
            DropIndex("dbo.HR_PayrollDetails", new[] { "EmployeeId" });
            DropIndex("dbo.HR_PayrollDetails", new[] { "PayrollId" });
            DropIndex("dbo.HR_EmployeeAdvances", new[] { "EmployeeId" });
            DropIndex("dbo.HR_EmployeeQualifications", new[] { "EmployeeId" });
            DropIndex("dbo.HR_EmployeeJobTitles", new[] { "EmployeeId" });
            DropIndex("dbo.HR_EmployeeDeductions", new[] { "EmployeeId" });
            DropIndex("dbo.HR_EmployeeAllowances", new[] { "AllowanceTypeId" });
            DropIndex("dbo.HR_EmployeeAllowances", new[] { "EmployeeId" });
            DropIndex("dbo.HR_AttendanceRecords", new[] { "EmployeeId" });
            DropTable("dbo.HR_Payrolls");
            DropTable("dbo.HR_PayrollDetails");
            DropTable("dbo.HR_EmployeeAdvances");
            DropTable("dbo.HR_EmployeeQualifications");
            DropTable("dbo.HR_EmployeeJobTitles");
            DropTable("dbo.HR_EmployeeDeductions");
            DropTable("dbo.HR_EmployeeAllowances");
            DropTable("dbo.HR_Employees");
            DropTable("dbo.HR_AttendanceRecords");
            DropTable("dbo.HR_AllowanceTypes");
        }
    }
}
