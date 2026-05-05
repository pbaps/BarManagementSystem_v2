using BarManagementSystem_v2.Models;
using System.Collections.Generic;
using System.Web.Mvc;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class CoordinatorDashboardViewModel
    {
        public List<AgendaItem> PendingItems { get; set; }
        public SelectList OpenSessions { get; set; }
        public int SelectedSessionId { get; set; }
        public List<int> SelectedItemIds { get; set; }
    }
}