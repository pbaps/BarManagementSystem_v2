namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class InitialDB : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.Answer",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        QuestionId = c.Int(nullable: false),
                        AnswerText = c.String(nullable: false),
                        IsCorrect = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Questions", t => t.QuestionId)
                .Index(t => t.QuestionId);
            
            CreateTable(
                "dbo.Questions",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Text = c.String(nullable: false),
                        Points = c.Double(nullable: false),
                        ExamId = c.Int(nullable: false),
                        QuestionTypeId = c.Int(nullable: false),
                        AssignedGraderId = c.Int(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Users", t => t.AssignedGraderId)
                .ForeignKey("dbo.Exam", t => t.ExamId)
                .ForeignKey("dbo.QuestionTypes", t => t.QuestionTypeId)
                .Index(t => t.ExamId)
                .Index(t => t.QuestionTypeId)
                .Index(t => t.AssignedGraderId);
            
            CreateTable(
                "dbo.Users",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        FullName = c.String(nullable: false),
                        Username = c.String(nullable: false, maxLength: 50),
                        Email = c.String(nullable: false),
                        IdentificationNumber = c.String(),
                        HashedPassword = c.String(nullable: false),
                        ProfilePicturePath = c.String(),
                        IsActive = c.Boolean(nullable: false),
                        CreatedAt = c.DateTime(nullable: false),
                        UserTypeId = c.Int(nullable: false),
                        ResetPasswordToken = c.String(),
                        ResetPasswordTokenExpiration = c.DateTime(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.UserTypes", t => t.UserTypeId)
                .Index(t => t.Username, unique: true)
                .Index(t => t.UserTypeId);
            
            CreateTable(
                "dbo.UserTypes",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        NameArabic = c.String(nullable: false),
                        NameEnglish = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.UserTypePermissions",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserTypeId = c.Int(nullable: false),
                        PermissionId = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Permissions", t => t.PermissionId)
                .ForeignKey("dbo.UserTypes", t => t.UserTypeId)
                .Index(t => t.UserTypeId)
                .Index(t => t.PermissionId);
            
            CreateTable(
                "dbo.Permissions",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 100),
                        Description = c.String(maxLength: 100),
                        Module = c.String(maxLength: 50),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.Exam",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ExamTypeId = c.Int(nullable: false),
                        Title = c.String(nullable: false, maxLength: 200),
                        StartTime = c.DateTime(nullable: false),
                        EndTime = c.DateTime(nullable: false),
                        DurationInMinutes = c.Int(nullable: false),
                        IsActive = c.Boolean(nullable: false),
                        ShowResultInstantly = c.Boolean(nullable: false),
                        PassingPercentage = c.Double(nullable: false),
                        MinPracticeYears = c.Int(),
                        RequiredApplicationStatusId = c.Int(),
                        RequirementsNote = c.String(maxLength: 500),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.ExamType", t => t.ExamTypeId)
                .ForeignKey("dbo.ApplicationStatuses", t => t.RequiredApplicationStatusId)
                .Index(t => t.ExamTypeId)
                .Index(t => t.RequiredApplicationStatusId);
            
            CreateTable(
                "dbo.ExamEnrollment",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ExamId = c.Int(nullable: false),
                        ExamApplicationId = c.Int(),
                        GraduateApplicationId = c.Int(),
                        IsCompleted = c.Boolean(nullable: false),
                        CompletedAt = c.DateTime(),
                        Score = c.Double(),
                        Result = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Exam", t => t.ExamId)
                .ForeignKey("dbo.ExamApplications", t => t.ExamApplicationId)
                .ForeignKey("dbo.GraduateApplication", t => t.GraduateApplicationId)
                .Index(t => t.ExamId)
                .Index(t => t.ExamApplicationId)
                .Index(t => t.GraduateApplicationId);
            
            CreateTable(
                "dbo.ExamApplications",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        FullName = c.String(nullable: false, maxLength: 200),
                        NationalIdNumber = c.String(nullable: false, maxLength: 50),
                        BirthDate = c.DateTime(nullable: false),
                        GenderId = c.Int(nullable: false),
                        MobileNumber = c.String(nullable: false, maxLength: 20),
                        WhatsAppNumber = c.String(maxLength: 20),
                        Email = c.String(nullable: false, maxLength: 100),
                        HighSchoolCertificatePath = c.String(),
                        BachelorCertificatePath = c.String(),
                        PersonalIdPath = c.String(),
                        ApplicationDate = c.DateTime(nullable: false),
                        Status = c.String(nullable: false, maxLength: 50),
                        RejectionReason = c.String(),
                        ExceptionReason = c.String(),
                        ExamScore = c.Double(),
                        ExamResult = c.String(),
                        TelegramChatId = c.Long(),
                        IsAccountCreated = c.Boolean(nullable: false),
                        TemporaryPassword = c.String(maxLength: 256),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Genders", t => t.GenderId)
                .Index(t => t.NationalIdNumber, unique: true)
                .Index(t => t.GenderId);
            
            CreateTable(
                "dbo.Genders",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 50),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.ExamQualifications",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        QualificationType = c.String(nullable: false, maxLength: 100),
                        UniversityName = c.String(),
                        GraduationYear = c.Int(nullable: false),
                        GradePercentage = c.Double(nullable: false),
                        ExamApplicationId = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.ExamApplications", t => t.ExamApplicationId)
                .Index(t => t.ExamApplicationId);
            
            CreateTable(
                "dbo.GraduateApplication",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ArabicName = c.String(nullable: false, maxLength: 200),
                        EnglishName = c.String(maxLength: 200),
                        NationalIdNumber = c.String(nullable: false, maxLength: 50),
                        NationalIdTypeId = c.Int(nullable: false),
                        BirthDate = c.DateTime(nullable: false),
                        BirthPlace = c.String(maxLength: 100),
                        Nationality = c.String(maxLength: 100),
                        GenderId = c.Int(nullable: false),
                        ApplicationStatusId = c.Int(nullable: false),
                        PersonalPhotoPath = c.String(maxLength: 500),
                        SubmissionDate = c.DateTime(nullable: false),
                        UserId = c.Int(),
                        ExamApplicationId = c.Int(),
                        TrainingStartDate = c.DateTime(),
                        TelegramChatId = c.Long(),
                        TraineeSerialNo = c.String(maxLength: 20),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.ApplicationStatuses", t => t.ApplicationStatusId)
                .ForeignKey("dbo.ExamApplications", t => t.ExamApplicationId)
                .ForeignKey("dbo.Genders", t => t.GenderId)
                .ForeignKey("dbo.NationalIdType", t => t.NationalIdTypeId)
                .ForeignKey("dbo.Users", t => t.UserId)
                .Index(t => t.NationalIdTypeId)
                .Index(t => t.GenderId)
                .Index(t => t.ApplicationStatusId)
                .Index(t => t.UserId)
                .Index(t => t.ExamApplicationId);
            
            CreateTable(
                "dbo.ApplicationStatuses",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 50),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.ContactInfo",
                c => new
                    {
                        Id = c.Int(nullable: false),
                        Governorate = c.String(maxLength: 100),
                        City = c.String(maxLength: 100),
                        Street = c.String(maxLength: 200),
                        BuildingNumber = c.String(maxLength: 20),
                        MobileNumber = c.String(maxLength: 20),
                        NationalMobileNumber = c.String(maxLength: 20),
                        HomePhoneNumber = c.String(maxLength: 20),
                        WhatsAppNumber = c.String(maxLength: 20),
                        Email = c.String(maxLength: 100),
                        EmergencyContactPerson = c.String(maxLength: 100),
                        EmergencyContactNumber = c.String(maxLength: 20),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.GraduateApplication", t => t.Id)
                .Index(t => t.Id);
            
            CreateTable(
                "dbo.NationalIdType",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.ExamType",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 100),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.QuestionTypes",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        Name = c.String(nullable: false, maxLength: 50),
                    })
                .PrimaryKey(t => t.Id);
            
            CreateTable(
                "dbo.AuditLogs",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        UserId = c.Int(),
                        Timestamp = c.DateTime(nullable: false),
                        Action = c.String(),
                        Controller = c.String(),
                        Details = c.String(),
                        IpAddress = c.String(),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.Users", t => t.UserId)
                .Index(t => t.UserId);
            
            CreateTable(
                "dbo.SystemSettings",
                c => new
                    {
                        SettingKey = c.String(nullable: false, maxLength: 100),
                        SettingValue = c.String(nullable: false),
                        Description = c.String(maxLength: 200),
                    })
                .PrimaryKey(t => t.SettingKey);
            
            CreateTable(
                "dbo.TraineeAnswers",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        ExamEnrollmentId = c.Int(nullable: false),
                        QuestionId = c.Int(nullable: false),
                        SelectedAnswerId = c.Int(),
                        EssayAnswerText = c.String(),
                        Score = c.Double(),
                        IsGraded = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.ExamEnrollment", t => t.ExamEnrollmentId)
                .ForeignKey("dbo.Questions", t => t.QuestionId)
                .ForeignKey("dbo.Answer", t => t.SelectedAnswerId)
                .Index(t => t.ExamEnrollmentId)
                .Index(t => t.QuestionId)
                .Index(t => t.SelectedAnswerId);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.TraineeAnswers", "SelectedAnswerId", "dbo.Answer");
            DropForeignKey("dbo.TraineeAnswers", "QuestionId", "dbo.Questions");
            DropForeignKey("dbo.TraineeAnswers", "ExamEnrollmentId", "dbo.ExamEnrollment");
            DropForeignKey("dbo.AuditLogs", "UserId", "dbo.Users");
            DropForeignKey("dbo.Questions", "QuestionTypeId", "dbo.QuestionTypes");
            DropForeignKey("dbo.Exam", "RequiredApplicationStatusId", "dbo.ApplicationStatuses");
            DropForeignKey("dbo.Questions", "ExamId", "dbo.Exam");
            DropForeignKey("dbo.Exam", "ExamTypeId", "dbo.ExamType");
            DropForeignKey("dbo.ExamEnrollment", "GraduateApplicationId", "dbo.GraduateApplication");
            DropForeignKey("dbo.GraduateApplication", "UserId", "dbo.Users");
            DropForeignKey("dbo.GraduateApplication", "NationalIdTypeId", "dbo.NationalIdType");
            DropForeignKey("dbo.GraduateApplication", "GenderId", "dbo.Genders");
            DropForeignKey("dbo.GraduateApplication", "ExamApplicationId", "dbo.ExamApplications");
            DropForeignKey("dbo.ContactInfo", "Id", "dbo.GraduateApplication");
            DropForeignKey("dbo.GraduateApplication", "ApplicationStatusId", "dbo.ApplicationStatuses");
            DropForeignKey("dbo.ExamEnrollment", "ExamApplicationId", "dbo.ExamApplications");
            DropForeignKey("dbo.ExamQualifications", "ExamApplicationId", "dbo.ExamApplications");
            DropForeignKey("dbo.ExamApplications", "GenderId", "dbo.Genders");
            DropForeignKey("dbo.ExamEnrollment", "ExamId", "dbo.Exam");
            DropForeignKey("dbo.Questions", "AssignedGraderId", "dbo.Users");
            DropForeignKey("dbo.UserTypePermissions", "UserTypeId", "dbo.UserTypes");
            DropForeignKey("dbo.UserTypePermissions", "PermissionId", "dbo.Permissions");
            DropForeignKey("dbo.Users", "UserTypeId", "dbo.UserTypes");
            DropForeignKey("dbo.Answer", "QuestionId", "dbo.Questions");
            DropIndex("dbo.TraineeAnswers", new[] { "SelectedAnswerId" });
            DropIndex("dbo.TraineeAnswers", new[] { "QuestionId" });
            DropIndex("dbo.TraineeAnswers", new[] { "ExamEnrollmentId" });
            DropIndex("dbo.AuditLogs", new[] { "UserId" });
            DropIndex("dbo.ContactInfo", new[] { "Id" });
            DropIndex("dbo.GraduateApplication", new[] { "ExamApplicationId" });
            DropIndex("dbo.GraduateApplication", new[] { "UserId" });
            DropIndex("dbo.GraduateApplication", new[] { "ApplicationStatusId" });
            DropIndex("dbo.GraduateApplication", new[] { "GenderId" });
            DropIndex("dbo.GraduateApplication", new[] { "NationalIdTypeId" });
            DropIndex("dbo.ExamQualifications", new[] { "ExamApplicationId" });
            DropIndex("dbo.ExamApplications", new[] { "GenderId" });
            DropIndex("dbo.ExamApplications", new[] { "NationalIdNumber" });
            DropIndex("dbo.ExamEnrollment", new[] { "GraduateApplicationId" });
            DropIndex("dbo.ExamEnrollment", new[] { "ExamApplicationId" });
            DropIndex("dbo.ExamEnrollment", new[] { "ExamId" });
            DropIndex("dbo.Exam", new[] { "RequiredApplicationStatusId" });
            DropIndex("dbo.Exam", new[] { "ExamTypeId" });
            DropIndex("dbo.UserTypePermissions", new[] { "PermissionId" });
            DropIndex("dbo.UserTypePermissions", new[] { "UserTypeId" });
            DropIndex("dbo.Users", new[] { "UserTypeId" });
            DropIndex("dbo.Users", new[] { "Username" });
            DropIndex("dbo.Questions", new[] { "AssignedGraderId" });
            DropIndex("dbo.Questions", new[] { "QuestionTypeId" });
            DropIndex("dbo.Questions", new[] { "ExamId" });
            DropIndex("dbo.Answer", new[] { "QuestionId" });
            DropTable("dbo.TraineeAnswers");
            DropTable("dbo.SystemSettings");
            DropTable("dbo.AuditLogs");
            DropTable("dbo.QuestionTypes");
            DropTable("dbo.ExamType");
            DropTable("dbo.NationalIdType");
            DropTable("dbo.ContactInfo");
            DropTable("dbo.ApplicationStatuses");
            DropTable("dbo.GraduateApplication");
            DropTable("dbo.ExamQualifications");
            DropTable("dbo.Genders");
            DropTable("dbo.ExamApplications");
            DropTable("dbo.ExamEnrollment");
            DropTable("dbo.Exam");
            DropTable("dbo.Permissions");
            DropTable("dbo.UserTypePermissions");
            DropTable("dbo.UserTypes");
            DropTable("dbo.Users");
            DropTable("dbo.Questions");
            DropTable("dbo.Answer");
        }
    }
}
