namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddCouncilAndCommittee2 : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.AgendaItems", "AssignedMemberName", c => c.String());
            AddColumn("dbo.AgendaItems", "AssignedCommitteeId", c => c.Int());
            CreateIndex("dbo.AgendaItems", "AssignedCommitteeId");
            AddForeignKey("dbo.AgendaItems", "AssignedCommitteeId", "dbo.Committees", "Id");
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.AgendaItems", "AssignedCommitteeId", "dbo.Committees");
            DropIndex("dbo.AgendaItems", new[] { "AssignedCommitteeId" });
            DropColumn("dbo.AgendaItems", "AssignedCommitteeId");
            DropColumn("dbo.AgendaItems", "AssignedMemberName");
        }
    }
}
