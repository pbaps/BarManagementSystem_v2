using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

 

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class TraineeIDCardViewModel
    {
        public string TraineeName { get; set; }
        public string NationalId { get; set; }
        public string SupervisorName { get; set; }
        public string University { get; set; }
        public string Governorate { get; set; }
        public DateTime? TrainingStartDate { get; set; }
        public DateTime ValidUntil { get; set; }
        public string PersonalPhotoPath { get; set; }
        public string BoardMemberName { get; set; }
        public string BoardMemberTitle { get; set; }
        public int CurrentYear { get; set; }

        // 💡 هذا هو الحقل الذي يطلبه الفيو ويسبب الخطأ (رقم العضوية الدائم)
        public string MembershipId { get; set; }
    }
}