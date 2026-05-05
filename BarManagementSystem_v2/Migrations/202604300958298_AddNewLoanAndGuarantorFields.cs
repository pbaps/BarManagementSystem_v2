namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddNewLoanAndGuarantorFields : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Guarantors", "BirthDate", c => c.DateTime());
            AddColumn("dbo.Guarantors", "MobileNumber", c => c.String());
            AddColumn("dbo.Guarantors", "HomePhoneNumber", c => c.String());
            AddColumn("dbo.Guarantors", "WorkPhoneNumber", c => c.String());
            AddColumn("dbo.Guarantors", "EmploymentDate", c => c.DateTime());
            AddColumn("dbo.Guarantors", "BasicSalary", c => c.Decimal(precision: 18, scale: 2));
            AddColumn("dbo.Guarantors", "HomeAddress", c => c.String());
            AddColumn("dbo.LoanApplications", "LoanReason", c => c.String());
            AddColumn("dbo.LoanApplications", "Governorate", c => c.String());
        }
        
        public override void Down()
        {
            DropColumn("dbo.LoanApplications", "Governorate");
            DropColumn("dbo.LoanApplications", "LoanReason");
            DropColumn("dbo.Guarantors", "HomeAddress");
            DropColumn("dbo.Guarantors", "BasicSalary");
            DropColumn("dbo.Guarantors", "EmploymentDate");
            DropColumn("dbo.Guarantors", "WorkPhoneNumber");
            DropColumn("dbo.Guarantors", "HomePhoneNumber");
            DropColumn("dbo.Guarantors", "MobileNumber");
            DropColumn("dbo.Guarantors", "BirthDate");
        }
    }
}
