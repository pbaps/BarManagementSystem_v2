namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddBoardMemberIdToUser : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Users", "BoardMemberId", c => c.Int());
            CreateIndex("dbo.Users", "BoardMemberId");
            AddForeignKey("dbo.Users", "BoardMemberId", "dbo.BoardMember", "Id");
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Users", "BoardMemberId", "dbo.BoardMember");
            DropIndex("dbo.Users", new[] { "BoardMemberId" });
            DropColumn("dbo.Users", "BoardMemberId");
        }
    }
}
