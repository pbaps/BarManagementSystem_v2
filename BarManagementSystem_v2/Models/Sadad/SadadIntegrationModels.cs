using System;
using System.Collections.Generic;

namespace BarManagementSystem_v2.Models
{
    // 1. طلب الاستعلام (Inquiry Request)
    public class SadadInquiryRequest
    {
        public string BillerId { get; set; }     // معرف النقابة في سداد
        public string BillingNo { get; set; }    // رقم الهوية أو المزاولة المدخل من المحامي
        public string RequestId { get; set; }    // رقم تسلسلي للطلب من سداد
    }

    // 2. الرد على الاستعلام (Inquiry Response)
    public class SadadInquiryResponse
    {
        public string Status { get; set; }       // "Success" أو "Error"
        public string ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
        public string CustomerName { get; set; } // اسم المحامي ليظهر في تطبيق البنك
        public List<SadadBillDTO> Bills { get; set; } = new List<SadadBillDTO>();
    }

    public class SadadBillDTO
    {
        public string BillNumber { get; set; }   // رقم المطالبة في نظامنا (VoucherId)
        public decimal BillAmount { get; set; }  // قيمة المطالبة
        public DateTime DueDate { get; set; }    // تاريخ الاستحقاق
        public string BillDescription { get; set; } // وصف المطالبة
    }

    // 3. طلب تأكيد الدفع (Payment Request)
    public class SadadPaymentRequest
    {
        public string BillerId { get; set; }
        public string BillNumber { get; set; }   // رقم القسيمة المراد سدادها
        public decimal AmountPaid { get; set; }  // المبلغ الذي تم خصمه
        public string SadadTransactionId { get; set; } // رقم العملية في شبكة سداد
        public string BankTraceNumber { get; set; }    // رقم المرجع البنكي
        public DateTime PaymentDate { get; set; }
    }

    // 4. الرد على تأكيد الدفع (Payment Response)
    public class SadadPaymentResponse
    {
        public string Status { get; set; }       // "Success" أو "Error"
        public string ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
        public string ReceiptNumber { get; set; } // رقم سند القبض الذي تم توليده لدينا
    }
}