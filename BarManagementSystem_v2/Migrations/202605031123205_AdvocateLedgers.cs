namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AdvocateLedgers : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.AdvocateLedger",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        AdvocateId = c.Int(nullable: false),
                        TransactionDate = c.DateTime(nullable: false),
                        TransactionType = c.String(nullable: false, maxLength: 100),
                        Debit = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Credit = c.Decimal(nullable: false, precision: 18, scale: 2),
                        Description = c.String(maxLength: 255),
                        ReferenceNumber = c.String(maxLength: 50),
                        CreatedBy = c.String(maxLength: 100),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.AdvocateId)
                .Index(t => t.AdvocateId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.AdvocateLedger", "AdvocateId", "dbo.GraduateApplication");
            DropIndex("dbo.AdvocateLedger", new[] { "AdvocateId" });
            DropTable("dbo.AdvocateLedger");
        }
    }
}
