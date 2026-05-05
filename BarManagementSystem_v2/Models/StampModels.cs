using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace BarManagementSystem_v2.Models
{
    // 1. المتعهدون
    public class StampContractor
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string NationalId { get; set; }
        public string Governorate { get; set; }
        public string Location { get; set; }
        public bool IsActive { get; set; } = true;
    }

    // 2. الدفاتر
    public class StampBook
    {
        public int Id { get; set; }
        public long StartSerial { get; set; }
        public long EndSerial { get; set; }
        public int Quantity { get; set; }
        public decimal ValuePerStamp { get; set; }
        public string CouncilDecisionRef { get; set; } // رقم قرار المجلس للتوريد
        public DateTime DateAdded { get; set; } = DateTime.Now;
        public string Status { get; set; } // "في المخزن", "مع المتعهد", "تم صرفه بالكامل"
    }

    // 3. الطوابع الفردية
    public class Stamp
    {
        public int Id { get; set; }
        public int StampBookId { get; set; }
        public long SerialNumber { get; set; }
        public decimal Value { get; set; }
        public string Status { get; set; } // "في المخزن", "مع المتعهد", "تم بيعه"

        public int? ContractorId { get; set; } // المتعهد الحالي المسؤول عنه
        public int? SoldToLawyerId { get; set; } // مربوط بجدول GraduateApplications
        public DateTime? DateSold { get; set; }

        public virtual StampBook StampBook { get; set; }
    }
}