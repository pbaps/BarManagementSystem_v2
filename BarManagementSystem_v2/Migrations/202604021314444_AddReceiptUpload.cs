namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddReceiptUpload : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.PaymentVoucher", "UploadedReceiptPath", c => c.String());
            AddColumn("dbo.PaymentVoucher", "IsReceiptUploaded", c => c.Boolean(nullable: false));
        }
        
        public override void Down()
        {
            DropColumn("dbo.PaymentVoucher", "IsReceiptUploaded");
            DropColumn("dbo.PaymentVoucher", "UploadedReceiptPath");
        }
    }
}
