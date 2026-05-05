namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddOathCeremoniesTable : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.OathCeremony",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Title = c.String(nullable: false, maxLength: 150),
                        CeremonyDate = c.DateTime(nullable: false),
                        Location = c.String(maxLength: 200),
                        Status = c.String(maxLength: 50),
                    })
                .PrimaryKey(t => t.Id);
            
            AddColumn("dbo.OathRequest", "OathCeremonyId", c => c.Int());
            CreateIndex("dbo.OathRequest", "OathCeremonyId");
            AddForeignKey("dbo.OathRequest", "OathCeremonyId", "dbo.OathCeremony", "Id");
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.OathRequest", "OathCeremonyId", "dbo.OathCeremony");
            DropIndex("dbo.OathRequest", new[] { "OathCeremonyId" });
            DropColumn("dbo.OathRequest", "OathCeremonyId");
            DropTable("dbo.OathCeremony");
        }
    }
}
