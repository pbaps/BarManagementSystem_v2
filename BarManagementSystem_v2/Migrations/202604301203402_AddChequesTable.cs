namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddChequesTable : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Cheques",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ChequeNumber = c.String(nullable: false, maxLength: 50),
                        DueDate = c.DateTime(nullable: false),
                        Amount = c.Decimal(nullable: false, precision: 18, scale: 2),
                        SourceBankName = c.String(nullable: false, maxLength: 100),
                        PayeeName = c.String(nullable: false, maxLength: 150),
                        Type = c.String(nullable: false),
                        Status = c.String(nullable: false),
                        StatusDate = c.DateTime(),
                        BankAccountId = c.Int(nullable: false),
                        Notes = c.String(),
                        ClearanceJournalEntryId = c.Int(),
                        CreatedAt = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.BankAccount", t => t.BankAccountId)
                .ForeignKey("dbo.JournalEntry", t => t.ClearanceJournalEntryId)
                .Index(t => t.BankAccountId)
                .Index(t => t.ClearanceJournalEntryId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Cheques", "ClearanceJournalEntryId", "dbo.JournalEntry");
            DropForeignKey("dbo.Cheques", "BankAccountId", "dbo.BankAccount");
            DropIndex("dbo.Cheques", new[] { "ClearanceJournalEntryId" });
            DropIndex("dbo.Cheques", new[] { "BankAccountId" });
            DropTable("dbo.Cheques");
        }
    }
}
