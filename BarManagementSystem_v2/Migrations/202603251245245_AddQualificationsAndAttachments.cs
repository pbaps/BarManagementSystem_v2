namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AddQualificationsAndAttachments : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Attachment",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        AttachmentTypeId = c.Int(nullable: false),
                        FilePath = c.String(nullable: false),
                        OriginalFileName = c.String(nullable: false),
                        UploadDate = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.AttachmentType", t => t.AttachmentTypeId)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.GraduateApplicationId)
                .Index(t => t.AttachmentTypeId);
            
            CreateTable(
                "dbo.AttachmentType",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 100),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.Qualification",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        GraduateApplicationId = c.Int(nullable: false),
                        QualificationTypeId = c.Int(nullable: false),
                        UniversityName = c.String(nullable: false, maxLength: 200),
                        Faculty = c.String(maxLength: 100),
                        Specialization = c.String(maxLength: 100),
                        GraduationYear = c.Int(nullable: false),
                        GradePercentage = c.Double(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .ForeignKey("dbo.QualificationType", t => t.QualificationTypeId)
                .Index(t => t.GraduateApplicationId)
                .Index(t => t.QualificationTypeId);
            
            CreateTable(
                "dbo.QualificationType",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 100),
                    })
                .PrimaryKey(t => t.Id);
            
            AddColumn("dbo.GraduateApplication", "Notes", c => c.String());
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.Qualification", "QualificationTypeId", "dbo.QualificationType");
            DropForeignKey("dbo.Qualification", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.Attachment", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.Attachment", "AttachmentTypeId", "dbo.AttachmentType");
            DropIndex("dbo.Qualification", new[] { "QualificationTypeId" });
            DropIndex("dbo.Qualification", new[] { "GraduateApplicationId" });
            DropIndex("dbo.Attachment", new[] { "AttachmentTypeId" });
            DropIndex("dbo.Attachment", new[] { "GraduateApplicationId" });
            DropColumn("dbo.GraduateApplication", "Notes");
            DropTable("dbo.QualificationType");
            DropTable("dbo.Qualification");
            DropTable("dbo.AttachmentType");
            DropTable("dbo.Attachment");
        }
    }
}
