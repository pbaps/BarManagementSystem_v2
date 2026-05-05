namespace BarManagementSystem_v2.Migrations
{
    using System;
    using System.Collections.Generic;
    using System.Data.Entity;
    using System.Data.Entity.Migrations;
    using System.Linq;
    using BarManagementSystem_v2.Helpers;
    using BarManagementSystem_v2.Models;

    internal sealed class Configuration : DbMigrationsConfiguration<BarManagementSystem_v2.Models.ApplicationDbContext>
    {
        public Configuration()
        {
            AutomaticMigrationsEnabled = false;
        }

        protected override void Seed(BarManagementSystem_v2.Models.ApplicationDbContext context)
        {
            if (!context.Genders.Any())
            {
                context.Genders.AddOrUpdate(g => g.Name,
                    new Gender { Name = "ذكر" },
                    new Gender { Name = "أنثى" }
                );
            }

            context.ApplicationStatuses.AddOrUpdate(s => s.Name,
                new ApplicationStatus { Name = "طلب جديد" },
                new ApplicationStatus { Name = "قيد المراجعة المبدئية" },
                new ApplicationStatus { Name = "بانتظار استكمال النواقص" },
                new ApplicationStatus { Name = "بانتظار رفع النموذج الموقع" },
                new ApplicationStatus { Name = "بانتظار الاعتماد النهائي" },
                new ApplicationStatus { Name = "بانتظار دفع الرسوم" },
                new ApplicationStatus { Name = "متدرب مقيد" },
                new ApplicationStatus { Name = "بانتظار دفع رسوم اليمين" },
                new ApplicationStatus { Name = "متدرب موقوف" },
                new ApplicationStatus { Name = "متدرب غير مستكمل" },
                new ApplicationStatus { Name = "محامي مزاول" },
                new ApplicationStatus { Name = "محامي متقاعد" },
                new ApplicationStatus { Name = "محامي غير مزاول" },
                new ApplicationStatus { Name = "مشطوب" },
                new ApplicationStatus { Name = "محامي متوفي" },
                new ApplicationStatus { Name = "مرفوض" }
            );

            context.ExamTypes.AddOrUpdate(et => et.Name,
                new ExamType { Name = "امتحان قبول" },
                new ExamType { Name = "امتحان إنهاء تدريب" },
                new ExamType { Name = "اختبار وظيفي" }
            );

            context.QuestionTypes.AddOrUpdate(x => x.Name,
                new QuestionType { Name = "اختيار من متعدد" },
                new QuestionType { Name = "صواب وخطأ" },
                new QuestionType { Name = "مقالي" }
            );

            context.BenefitTypes.AddOrUpdate(b => b.Name,
                new BenefitType { Name = "راتب تقاعدي (شهري)", Description = "يصرف شهرياً للمحامي المتقاعد أو ورثته الشرعيين.", IsRecurring = true },
                new BenefitType { Name = "مكافأة زمالة", Description = "مبلغ مقطوع يصرف لمرة واحدة عند الوفاة.", IsRecurring = false },
                new BenefitType { Name = "مصاريف جنازة", Description = "مبلغ مقطوع يصرف للمساعدة في مراسم الدفن.", IsRecurring = false }
            );

            var permissions = new List<Permission>
            {
                new Permission { Name = "ManagePermissions", Description = "إدارة مصفوفة الصلاحيات", Module = "النظام" },
                new Permission { Name = "AuditLogs", Description = "مشاهدة سجلات التدقيق", Module = "النظام" },
                new Permission { Name = "SystemSettings_View", Description = "عرض إعدادات النظام", Module = "النظام" },
                new Permission { Name = "SystemSettings_Edit", Description = "تعديل إعدادات النظام", Module = "النظام" },
                new Permission { Name = "System_Admin", Description = "صلاحيات النظام العليا (المحرك الآلي، استيراد وترحيل)", Module = "النظام" },
                new Permission { Name = "LookupTables_Manage", Description = "إدارة الجداول المساعدة (المؤهلات، المرفقات، العملات...)", Module = "النظام" },

                new Permission { Name = "Users", Description = "عرض قائمة المستخدمين", Module = "المستخدمين" },
                new Permission { Name = "Users_Create", Description = "إضافة مستخدم جديد", Module = "المستخدمين" },
                new Permission { Name = "Users_Edit", Description = "تعديل بيانات مستخدم", Module = "المستخدمين" },
                new Permission { Name = "Users_Delete", Description = "حذف/تعطيل مستخدم", Module = "المستخدمين" },
                new Permission { Name = "UserTypes", Description = "إدارة أنواع الصلاحيات والأدوار", Module = "المستخدمين" },
                new Permission { Name = "BoardMembers", Description = "إدارة أعضاء المجلس والنقابة", Module = "المستخدمين" },

                new Permission { Name = "Profile_View", Description = "عرض الملف الشخصي", Module = "المستخدمين" },
                new Permission { Name = "Profile_Edit", Description = "تعديل الملف الشخصي وكلمة المرور", Module = "المستخدمين" },

                new Permission { Name = "Exams_Manage", Description = "إدارة الامتحانات، بنك الأسئلة، واللجان الشفوية", Module = "الامتحانات" },
                new Permission { Name = "Exams_Results", Description = "عرض نتائج الامتحانات", Module = "الامتحانات" },
                new Permission { Name = "Exams_Results_Edit", Description = "تعديل درجات الامتحان", Module = "الامتحانات" },
                new Permission { Name = "Exams_Results_Approve", Description = "اعتماد النتائج وترحيلها للملفات", Module = "الامتحانات" },
                new Permission { Name = "CanExport", Description = "تصدير البيانات والنتائج", Module = "الامتحانات" },
                new Permission { Name = "CanImport", Description = "استيراد الأسئلة والنتائج", Module = "الامتحانات" },

                new Permission { Name = "ExamApplications_View", Description = "عرض طلبات الانتساب للامتحان", Module = "شؤون المهنة" },
                new Permission { Name = "ExamApplications_Decide", Description = "قبول/رفض طلبات الامتحان", Module = "شؤون المهنة" },
                new Permission { Name = "ExamApplications_Exempt", Description = "منح استثناء من الامتحان", Module = "شؤون المهنة" },

                new Permission { Name = "GraduateApplications_View", Description = "عرض سجل الخريجين والبرنامج التدريبي", Module = "شؤون المهنة" },
                new Permission { Name = "GraduateApplications_Add", Description = "إضافة طلب خريج/دورة تدريبية جديدة", Module = "شؤون المهنة" },
                new Permission { Name = "GraduateApplications_Edit", Description = "تعديل طلبات الخريجين والأبحاث والمحاضرات", Module = "شؤون المهنة" },
                new Permission { Name = "GraduateApplications_Delete", Description = "حذف طلبات الخريجين والدورات", Module = "شؤون المهنة" },

                new Permission { Name = "GraduateApplications_Approve", Description = "منح موافقة مبدئية للمتدرب", Module = "شؤون المهنة" },
                new Permission { Name = "Committee_FinalApprove", Description = "الاعتماد النهائي من اللجنة (لطلبات الانتساب والنقل والوقف)", Module = "شؤون المهنة" },

                new Permission { Name = "Trainees_View", Description = "عرض سجل المحامين المتدربين العام", Module = "شؤون المهنة" },
                new Permission { Name = "Advocates_View", Description = "عرض سجل المحامين المزاولين", Module = "شؤون المهنة" },

                new Permission { Name = "OathCeremonies_Manage", Description = "إدارة جلسات حلف اليمين وتخريج المحامين", Module = "شؤون المهنة" },
                new Permission { Name = "Certificates_Issue", Description = "إصدار الإفادات وكتب البنوك للمحامين", Module = "شؤون المهنة" },

                new Permission { Name = "Financials_View", Description = "عرض اللوحة المالية المتقدمة والإيرادات", Module = "المالية" },
                new Permission { Name = "Financials_Add", Description = "إدخال القيود المحاسبية اليدوية وتعديلها", Module = "المالية" },
                new Permission { Name = "PaymentVouchers_View", Description = "عرض قسائم الدفع والمطالبات", Module = "المالية" },
                new Permission { Name = "PaymentVouchers_Add", Description = "إصدار قسيمة دفع جديدة", Module = "المالية" },
                new Permission { Name = "PaymentVouchers_Edit", Description = "تعديل واعتماد قسائم الرسوم والمطالبات", Module = "المالية" },
                new Permission { Name = "PaymentVouchers_Delete", Description = "حذف/إلغاء قسيمة مالية", Module = "المالية" },
                new Permission { Name = "Receipts_Add", Description = "التحصيل وتدقيق واعتماد الإيصالات المرفوعة", Module = "المالية" },

                new Permission { Name = "AdvocateLedger_View", Description = "استعراض صندوق المحامي وإصدار براءة الذمة", Module = "المالية" },


                new Permission { Name = "Pensions_Manage", Description = "إدارة قوانين ومعايير التقاعد (محرك التقاعد)", Module = "التقاعد والورثة" },
                new Permission { Name = "Heirs_Manage", Description = "إدارة بيانات الورثة ومتابعة تجديد الوثائق الثبوتية", Module = "التقاعد والورثة" },

                new Permission { Name = "Contracts_View", Description = "عرض سجل التصديقات والوكالات", Module = "التصديقات والوكالات" },
                new Permission { Name = "Contracts_Add", Description = "إصدار وتصديق وكالة أو عقد جديد", Module = "التصديقات والوكالات" },
                new Permission { Name = "Contracts_Edit", Description = "تعديل ورفع الوثائق الممسوحة للتصديقات", Module = "التصديقات والوكالات" },

                new Permission { Name = "Council_View", Description = "عرض سجل جلسات المجلس وقراراته", Module = "المجلس واللجان" },
                new Permission { Name = "Council_Edit", Description = "إدارة وعقد جلسات المجلس، واعتماد القرارات", Module = "المجلس واللجان" },
                new Permission { Name = "Committees_View", Description = "عرض سجل وتفاصيل اللجان المنعقدة", Module = "المجلس واللجان" },
                new Permission { Name = "Committees_Edit", Description = "إدارة لجان التحقيق والشكاوى", Module = "المجلس واللجان" },

                new Permission { Name = "Stamps_Inventory", Description = "إدارة مخزون الطوابع والمتعهدين", Module = "الطوابع" },
                new Permission { Name = "Stamps_Issue", Description = "صرف دفاتر الطوابع للمتعهدين", Module = "الطوابع" },
                new Permission { Name = "Stamps_Sales", Description = "تسجيل ومتابعة مبيعات الطوابع", Module = "الطوابع" },
                new Permission { Name = "Stamps_Financials", Description = "تسوية وتحويل حصص الطوابع للبنك", Module = "الطوابع" },

                new Permission { Name = "Loans_View", Description = "استعراض طلبات وملفات القروض", Module = "القروض والسلف" },
                new Permission { Name = "Loans_Manage", Description = "إنشاء وصرف وتعديل شروط القروض", Module = "القروض والسلف" },

                // ⬇️ ⬇️ الإضافات الجديدة الخاصة بنظام الموارد البشرية والرواتب ⬇️ ⬇️
                new Permission { Name = "HR_View", Description = "استعراض ملفات الموظفين الشاملة", Module = "الموارد البشرية" },
                new Permission { Name = "HR_Manage", Description = "إدارة الموظفين (إضافة/تعديل/مؤهلات/علاوات)", Module = "الموارد البشرية" },
                new Permission { Name = "Attendance_Manage", Description = "إدارة الحضور والانصراف (GPS) والإجازات", Module = "الموارد البشرية" },
                new Permission { Name = "Payroll_Manage", Description = "إعداد واعتماد مسير الرواتب وإدارة السلف", Module = "الموارد البشرية" }
                // ⬆️ ⬆️ نهاية الإضافات ⬆️ ⬆️
            };

            foreach (var perm in permissions)
            {
                context.Permissions.AddOrUpdate(p => p.Name, perm);
            }
            context.SaveChanges();

            // ========================================================
            // 3. التأسيس المحاسبي: العملات والبنوك والحسابات
            // ========================================================
            context.Currencies.AddOrUpdate(c => c.Symbol,
                new Currency { Name = "شيكل", Symbol = "₪", IsLocal = true },
                new Currency { Name = "دولار", Symbol = "$", IsLocal = false },
                new Currency { Name = "دينار أردني", Symbol = "JD", IsLocal = false }
            );
            context.SaveChanges();

            var nisCurrency = context.Currencies.FirstOrDefault(c => c.Symbol == "₪");

            // شجرة الحسابات الأساسية
            context.Accounts.AddOrUpdate(a => a.Code,
                new Account { Code = "1101", Name = "الصندوق النقدي الرئيسي", IsTransactional = true },
                new Account { Code = "1102", Name = "بنك فلسطين - جاري", IsTransactional = true },
                new Account { Code = "1201", Name = "ذمم سلف وقروض المحامين", IsTransactional = true },
                new Account { Code = "2101", Name = "أمانات طوابع المتعهدين", IsTransactional = true },
                new Account { Code = "2201", Name = "دائني رواتب التقاعد", IsTransactional = true },
                new Account { Code = "4", Name = "إيرادات عامة", IsTransactional = false },
                new Account { Code = "4101", Name = "إيرادات رسوم التسجيل", IsTransactional = true },
                new Account { Code = "4102", Name = "إيرادات رسوم أداء اليمين", IsTransactional = true },
                new Account { Code = "4103", Name = "إيرادات مبيعات الطوابع", IsTransactional = true },
                new Account { Code = "5101", Name = "مصروفات بنكية", IsTransactional = true },
                 new Account { Code = "1202", Name = "سلف موظفي النقابة", IsTransactional = true }, // أصول متداولة
                 new Account { Code = "2202", Name = "ذمم أمانات التأمين الصحي", IsTransactional = true }, // خصوم متداولة
                 new Account { Code = "5102", Name = "مصاريف الرواتب والأجور", IsTransactional = true } // مصروفات
            );
            context.SaveChanges();

            var bankAccountGl = context.Accounts.FirstOrDefault(a => a.Code == "1102");
            var revRegistration = context.Accounts.FirstOrDefault(a => a.Code == "4101");
            var revOath = context.Accounts.FirstOrDefault(a => a.Code == "4102");

            // الحسابات البنكية الفعلية
            context.BankAccounts.AddOrUpdate(b => b.AccountNumber,
                new BankAccount
                {
                    BankName = "بنك فلسطين",
                    AccountName = "نقابة المحامين - جاري شيكل",
                    AccountNumber = "1000123",
                    CurrencyId = nisCurrency.Id,
                    RelatedAccountId = bankAccountGl.Id,
                    IsActive = true
                }
            );
            context.SaveChanges();

            var primaryBank = context.BankAccounts.FirstOrDefault(b => b.AccountNumber == "1000123");

            // أنواع الرسوم
            context.FeeTypes.AddOrUpdate(f => f.Name,
                new FeeType
                {
                    Name = "رسوم تسجيل متدرب",
                    DefaultAmount = 15,
                    BankAccountId = primaryBank.Id,
                    RevenueAccountId = revRegistration.Id,
                    IsActive = true
                },
                new FeeType
                {
                    Name = "رسوم أداء اليمين القانونية",
                    DefaultAmount = 205,
                    BankAccountId = primaryBank.Id,
                    RevenueAccountId = revOath.Id,
                    IsActive = true
                },
                new FeeType
                {
                    Name = "رسوم مبيعات طوابع",
                    DefaultAmount = 0,
                    BankAccountId = primaryBank.Id,
                    RevenueAccountId = revRegistration.Id,
                    LawyerPercentage = 0.40m,
                    BarSharePercentage = 0.60m,
                    IsActive = true
                }
            );
            context.SaveChanges();

            // =========================================================
            // 4. الإعدادات الافتراضية (System Settings)
            // =========================================================
            var defaultSettings = new List<SystemSetting>
            {
                new SystemSetting { SettingKey = "ExamRegistrationStartDate", SettingValue = DateTime.Now.ToString("yyyy-MM-dd"), Description = "تاريخ بدء التسجيل للامتحان" },
                new SystemSetting { SettingKey = "ExamRegistrationEndDate", SettingValue = DateTime.Now.AddDays(30).ToString("yyyy-MM-dd"), Description = "تاريخ انتهاء التسجيل للامتحان" },
                new SystemSetting { SettingKey = "MinHighSchoolScore", SettingValue = "75", Description = "الحد الأدنى لمعدل الثانوية" },
                new SystemSetting { SettingKey = "MinBachelorScore", SettingValue = "65", Description = "الحد الأدنى لمعدل الجامعة" },
                new SystemSetting { SettingKey = "IsExamFeeEnabled", SettingValue = "false", Description = "تفعيل رسوم التسجيل للامتحان" },
                new SystemSetting { SettingKey = "ExamFeeAmount", SettingValue = "0", Description = "قيمة رسوم الامتحان" }
            };

            var oathFee = context.FeeTypes.FirstOrDefault(f => f.Name.Contains("أداء اليمين"));
            if (oathFee != null)
            {
                defaultSettings.Add(new SystemSetting { SettingKey = "Fee_OathRegistration", SettingValue = oathFee.Id.ToString(), ValueInt = oathFee.Id, Description = "نوع رسم أداء اليمين للترحيل الآلي" });
            }

            foreach (var setting in defaultSettings)
            {
                context.SystemSettings.AddOrUpdate(s => s.SettingKey, setting);
            }
            context.SaveChanges();

            // =========================================================
            // 5. المدير العام (Super Admin)
            // =========================================================
            var adminRole = context.UserTypes.FirstOrDefault(r => r.NameEnglish == "Admin");
            if (adminRole == null)
            {
                adminRole = new UserType { NameArabic = "مدير النظام", NameEnglish = "Admin" };
                context.UserTypes.Add(adminRole);
                context.SaveChanges();
            }

            // منح كافة الصلاحيات للمدير
            var allPermissions = context.Permissions.ToList();
            foreach (var perm in allPermissions)
            {
                if (!context.UserTypePermissions.Any(up => up.UserTypeId == adminRole.Id && up.PermissionId == perm.Id))
                {
                    context.UserTypePermissions.Add(new UserTypePermission { UserTypeId = adminRole.Id, PermissionId = perm.Id });
                }
            }
            context.SaveChanges();

            // =========================================================
            // 6. تأسيس دور عضو المجلس (Council Member Role) ومنحه الصلاحيات الأساسية
            // =========================================================
            var councilRole = context.UserTypes.FirstOrDefault(r => r.NameEnglish == "CouncilMember");
            if (councilRole == null)
            {
                councilRole = new UserType { NameArabic = "عضو مجلس نقابة / لجنة", NameEnglish = "CouncilMember" };
                context.UserTypes.Add(councilRole);
                context.SaveChanges();
            }

            var defaultCouncilPermissions = new[] {
                "Council_View",
                "Committees_View",
                "Profile_View",
                "Profile_Edit"
            };


            // =========================================================
            // 7. تأسيس السنة المالية الأولى (الشرارة الأولى للنظام)
            // =========================================================
            if (!context.FiscalYears.Any())
            {
                context.FiscalYears.AddOrUpdate(y => y.Name,
                    new FiscalYear
                    {
                        Name = DateTime.Now.Year.ToString(),
                        StartDate = new DateTime(DateTime.Now.Year, 1, 1),
                        EndDate = new DateTime(DateTime.Now.Year, 12, 31),
                        IsCurrent = true,
                        IsClosed = false,
                        CreatedByUserId = adminRole.Id.ToString(),
                        CreationDate = DateTime.Now
                    }
                );
                context.SaveChanges();
            }

            foreach (var permName in defaultCouncilPermissions)
            {
                var perm = context.Permissions.FirstOrDefault(p => p.Name == permName);
                if (perm != null)
                {
                    if (!context.UserTypePermissions.Any(up => up.UserTypeId == councilRole.Id && up.PermissionId == perm.Id))
                    {
                        context.UserTypePermissions.Add(new UserTypePermission
                        {
                            UserTypeId = councilRole.Id,
                            PermissionId = perm.Id
                        });
                    }
                }
            }
            context.SaveChanges();

            // إنشاء المستخدم (Admin)
            context.Users.AddOrUpdate(u => u.Username,
                new User
                {
                    FullName = "مدير النظام الرئيسي",
                    Username = "admin",
                    Email = "admin@pba.ps",
                    IsActive = true,
                    UserTypeId = adminRole.Id,
                    HashedPassword = PasswordHelper.HashPassword("Admin@123"),
                    CreatedAt = DateTime.Now,
                    ProfilePicturePath = ""
                }
            );
            context.SaveChanges();
        }
    }
}