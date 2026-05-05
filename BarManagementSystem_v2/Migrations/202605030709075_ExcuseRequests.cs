namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class ExcuseRequests : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.ExcuseRequests",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        EmployeeId = c.Int(nullable: false),
                        ExcuseDate = c.DateTime(nullable: false),
                        StartTime = c.Time(nullable: false, precision: 7),
                        EndTime = c.Time(nullable: false, precision: 7),
                        Reason = c.String(),
                        Status = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.HR_Employees", t => t.EmployeeId)
                .Index(t => t.EmployeeId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.ExcuseRequests", "EmployeeId", "dbo.HR_Employees");
            DropIndex("dbo.ExcuseRequests", new[] { "EmployeeId" });
            DropTable("dbo.ExcuseRequests");
        }
    }
}
