using System.Collections.Generic;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    // هذا الكلاس يمثل الصفحة بالكامل
    public class RolePermissionsViewModel
    {
        public int UserTypeId { get; set; }
        public string UserTypeName { get; set; }
        public List<PermissionEditorItem> Permissions { get; set; }

        public RolePermissionsViewModel()
        {
            Permissions = new List<PermissionEditorItem>();
        }
    }

    // هذا الكلاس يمثل سطر واحد (صلاحية واحدة)
    public class PermissionEditorItem
    {
        public int PermissionId { get; set; }
        public string PermissionName { get; set; }     // الاسم البرمجي (Example: Users_Create)
        public string PermissionDescription { get; set; } // الاسم العربي (Example: إضافة مستخدم)
        public string Module { get; set; } // القسم (مثلاً: المستخدمين، المالية)
        public bool IsSelected { get; set; }
    }
}