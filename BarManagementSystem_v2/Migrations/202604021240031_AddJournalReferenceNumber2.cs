namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddJournalReferenceNumber2 : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Currency",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 50),
                        Symbol = c.String(nullable: false, maxLength: 10),
                        IsLocal = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id);
            
            AddColumn("dbo.BankAccount", "CurrencyId", c => c.Int(nullable: false));
            AddColumn("dbo.PaymentVoucher", "ExpiryDate", c => c.DateTime(nullable: false));
            AddColumn("dbo.SystemSettings", "ValueInt", c => c.Int());
            CreateIndex("dbo.BankAccount", "CurrencyId");
            AddForeignKey("dbo.BankAccount", "CurrencyId", "dbo.Currency", "Id");
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.BankAccount", "CurrencyId", "dbo.Currency");
            DropIndex("dbo.BankAccount", new[] { "CurrencyId" });
            DropColumn("dbo.SystemSettings", "ValueInt");
            DropColumn("dbo.PaymentVoucher", "ExpiryDate");
            DropColumn("dbo.BankAccount", "CurrencyId");
            DropTable("dbo.Currency");
        }
    }
}
