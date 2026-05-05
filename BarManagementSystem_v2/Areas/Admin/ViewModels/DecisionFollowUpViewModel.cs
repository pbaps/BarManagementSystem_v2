using BarManagementSystem_v2.Models;
using System.Collections.Generic;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class DecisionFollowUpViewModel
    {
        public List<AgendaItem> PendingDecisions { get; set; } // بانتظار التعيين
        public List<AgendaItem> AssignedDecisions { get; set; } // قيد التنفيذ (للمراقبة)
        public SelectList EmployeesList { get; set; }
        public Dictionary<string, string> EmployeeNameMap { get; set; }
    }
}