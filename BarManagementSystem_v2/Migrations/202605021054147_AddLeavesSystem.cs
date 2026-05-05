namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddLeavesSystem : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.HR_EmployeeLeaveBalances",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        Year = c.Int(nullable: false),
                        EarnedDays = c.Decimal(nullable: false, precision: 18, scale: 2),
                        CarriedOverDays = c.Decimal(nullable: false, precision: 18, scale: 2),
                        UsedDays = c.Decimal(nullable: false, precision: 18, scale: 2),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.HR_Employees", t => t.EmployeeId)
                .Index(t => t.EmployeeId);
            
            CreateTable(
                "dbo.HR_LeaveRequests",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        LeaveTypeId = c.Int(nullable: false),
                        StartDate = c.DateTime(nullable: false),
                        EndDate = c.DateTime(nullable: false),
                        TotalDays = c.Int(nullable: false),
                        ReturnDate = c.DateTime(),
                        Notes = c.String(),
                        AttachmentPath = c.String(),
                        Status = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.HR_Employees", t => t.EmployeeId)
                .ForeignKey("dbo.HR_LeaveTypes", t => t.LeaveTypeId)
                .Index(t => t.EmployeeId)
                .Index(t => t.LeaveTypeId);
            
            CreateTable(
                "dbo.HR_LeaveTypes",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false),
                        DefaultDays = c.Int(nullable: false),
                        PayPercentage = c.Decimal(nullable: false, precision: 18, scale: 2),
                        DeductsFromAnnualLeave = c.Boolean(nullable: false),
                        RequiresAttachment = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.HR_OfficialHolidays",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        OccasionName = c.String(nullable: false),
                        HolidayDate = c.DateTime(nullable: false),
                        IsPaid = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.HR_LeaveRequests", "LeaveTypeId", "dbo.HR_LeaveTypes");
            DropForeignKey("dbo.HR_LeaveRequests", "EmployeeId", "dbo.HR_Employees");
            DropForeignKey("dbo.HR_EmployeeLeaveBalances", "EmployeeId", "dbo.HR_Employees");
            DropIndex("dbo.HR_LeaveRequests", new[] { "LeaveTypeId" });
            DropIndex("dbo.HR_LeaveRequests", new[] { "EmployeeId" });
            DropIndex("dbo.HR_EmployeeLeaveBalances", new[] { "EmployeeId" });
            DropTable("dbo.HR_OfficialHolidays");
            DropTable("dbo.HR_LeaveTypes");
            DropTable("dbo.HR_LeaveRequests");
            DropTable("dbo.HR_EmployeeLeaveBalances");
        }
    }
}
