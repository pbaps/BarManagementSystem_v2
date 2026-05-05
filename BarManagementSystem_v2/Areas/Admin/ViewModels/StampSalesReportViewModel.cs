using System;
using System.Collections.Generic;

namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class StampSalesReportViewModel
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int? ContractorId { get; set; }

        public int TotalQuantity { get; set; }
        public decimal TotalValue { get; set; }
        public decimal TotalLawyerShare { get; set; }
        public decimal TotalBarShare { get; set; }

        public List<StampSaleItemDto> Sales { get; set; } = new List<StampSaleItemDto>();
    }

    public class StampSaleItemDto
    {
        public DateTime SaleDate { get; set; }
        public string ContractorName { get; set; }
        public string LawyerName { get; set; }
        public long SerialNumber { get; set; }
        public decimal Value { get; set; }
        public decimal LawyerShare { get; set; }
        public decimal BarShare { get; set; }
    }
}