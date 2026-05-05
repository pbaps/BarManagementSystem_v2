namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddStampSystem2 : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.StampBookIssuances",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ContractorId = c.Int(nullable: false),
                        StampBookId = c.Int(nullable: false),
                        PaymentVoucherId = c.Int(nullable: false),
                        IssuanceDate = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.StampContractor", t => t.ContractorId)
                .ForeignKey("dbo.PaymentVoucher", t => t.PaymentVoucherId)
                .ForeignKey("dbo.StampBook", t => t.StampBookId)
                .Index(t => t.ContractorId)
                .Index(t => t.StampBookId)
                .Index(t => t.PaymentVoucherId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.StampBookIssuances", "StampBookId", "dbo.StampBook");
            DropForeignKey("dbo.StampBookIssuances", "PaymentVoucherId", "dbo.PaymentVoucher");
            DropForeignKey("dbo.StampBookIssuances", "ContractorId", "dbo.StampContractor");
            DropIndex("dbo.StampBookIssuances", new[] { "PaymentVoucherId" });
            DropIndex("dbo.StampBookIssuances", new[] { "StampBookId" });
            DropIndex("dbo.StampBookIssuances", new[] { "ContractorId" });
            DropTable("dbo.StampBookIssuances");
        }
    }
}
