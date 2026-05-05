using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity;
using System.Linq;
using System.Web.Http;

namespace BarManagementSystem_v2.Controllers.Api
{
    [RoutePrefix("api/sadad")]
    // [SadadSignature] // يتم فك التعليق عند الانتقال للربط الرسمي لتفعيل التوقيع الرقمي
    public class SadadController : ApiController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ============================================================
        // 1. الاستعلام عن الفواتير المستحقة (Inquiry)
        // ============================================================
        [HttpPost]
        [Route("inquiry")]
        public IHttpActionResult BillInquiry([FromBody] SadadInquiryRequest request)
        {
            // 1. التحقق من وصول البيانات
            if (request == null || string.IsNullOrEmpty(request.BillingNo))
                return Ok(new SadadInquiryResponse { Status = "Error", ErrorCode = "400", ErrorMessage = "بيانات الاستعلام غير مكتملة." });

            // 2. التحقق من رقم المفوتر (Biller ID) من ملف Web.config
            string myBillerId = ConfigurationManager.AppSettings["Sadad_BillerId"];
            if (request.BillerId != myBillerId)
                return Ok(new SadadInquiryResponse { Status = "Error", ErrorCode = "401", ErrorMessage = "معرف المفوتر غير صحيح." });

            string billingNo = request.BillingNo;

            // 3. البحث عن العضو (خريج أو متدرب) بالهوية أو الرقم النقابي
            var member = db.GraduateApplications.FirstOrDefault(a => a.NationalIdNumber == billingNo || a.TraineeSerialNo == billingNo);

            if (member == null)
                return Ok(new SadadInquiryResponse { Status = "Error", ErrorCode = "404", ErrorMessage = "المشترك غير موجود في نظام النقابة." });

            // 4. جلب القسائم الصادرة والتي لم تسدد أو بانتظار الاعتماد
            var pendingVouchers = db.PaymentVouchers
                .Where(v => v.GraduateApplicationId == member.Id
                       && v.Status != "مسدد"
                       && v.Status != "مسدد إلكترونياً - بانتظار الاعتماد")
                .ToList();

            return Ok(new SadadInquiryResponse
            {
                Status = "Success",
                CustomerName = member.ArabicName,
                Bills = pendingVouchers.Select(v => new SadadBillDTO
                {
                    BillNumber = v.Id.ToString(),
                    BillAmount = v.TotalAmount,
                    DueDate = v.ExpiryDate,
                    BillDescription = $"مطالبة مالية رقم {v.Id} - {v.CheckNumber}"
                }).ToList()
            });
        }

        // ============================================================
        // 2. معالجة الدفع الإلكتروني (Payment)
        // ============================================================
        [HttpPost]
        [Route("payment")]
        public IHttpActionResult PayBill([FromBody] SadadPaymentRequest request)
        {
            // 1. التحقق من وصول البيانات ورقم المفوتر
            string myBillerId = ConfigurationManager.AppSettings["Sadad_BillerId"];
            if (request == null || request.BillerId != myBillerId)
                return Ok(new SadadPaymentResponse { Status = "Error", ErrorCode = "401", ErrorMessage = "معرف المفوتر غير صحيح أو البيانات ناقصة." });

            if (string.IsNullOrEmpty(request.BillNumber))
                return Ok(new SadadPaymentResponse { Status = "Error", ErrorCode = "400", ErrorMessage = "رقم الفاتورة مطلوب." });

            if (!int.TryParse(request.BillNumber, out int voucherId))
                return Ok(new SadadPaymentResponse { Status = "Error", ErrorCode = "400", ErrorMessage = "صيغة رقم الفاتورة غير صحيحة." });

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var voucher = db.PaymentVouchers
                        .Include(v => v.GraduateApplication)
                        .FirstOrDefault(v => v.Id == voucherId);

                    // 2. التحقق من حالة القسيمة في قاعدة البيانات
                    if (voucher == null || voucher.Status == "مسدد" || voucher.Status == "مسدد إلكترونياً - بانتظار الاعتماد")
                        return Ok(new SadadPaymentResponse { Status = "Error", ErrorCode = "409", ErrorMessage = "القسيمة غير صالحة للسداد أو بانتظار الاعتماد الإداري." });

                    if (voucher.TotalAmount != request.AmountPaid)
                        return Ok(new SadadPaymentResponse { Status = "Error", ErrorCode = "400", ErrorMessage = "المبلغ المدفوع لا يطابق قيمة الفاتورة الأصلية." });

                    // 3. توليد رقم الإيصال المالي (SequenceNumber) لضمان التسلسل السنوي
                    int currentYear = DateTime.Now.Year;
                    int nextSeq = db.Database.SqlQuery<int>(
                        "SELECT ISNULL(MAX(SequenceNumber), 0) + 1 FROM Receipts WITH (UPDLOCK, SERIALIZABLE) WHERE Year = @p0",
                        currentYear
                    ).Single();

                    // 4. إنشاء سند القبض (Receipt) وحفظه
                    var receipt = new Receipt
                    {
                        Id = voucher.Id,
                        Year = currentYear,
                        SequenceNumber = nextSeq,
                        BankReceiptNumber = request.SadadTransactionId, // تخزين رقم حركة سداد كمرجع بنكي
                        BankPaymentDate = request.PaymentDate != DateTime.MinValue ? request.PaymentDate : DateTime.Now,
                        CreationDate = DateTime.Now,
                        IssuedByUserId = 0, // القيمة 0 تعني دفع إلكتروني آلي
                        IssuedByUserName = "E-SADAD System"
                    };
                    db.Receipts.Add(receipt);

                    // 5. تحديث حالة القسيمة (جانب مالي) مع تعليق الجانب الإداري للموظف
                    voucher.Status = "مسدد إلكترونياً - بانتظار الاعتماد";
                    voucher.IsReceiptUploaded = false;

                    // ⚠️ ملاحظة: تم استثناء كود تغيير حالة المحامي (StatusId) لضمان الرقابة البشرية

                    db.SaveChanges();
                    transaction.Commit();

                    // 6. التكامل المحاسبي (اختياري - ترحيل القيد)
                    try
                    {
                        using (var accService = new BarManagementSystem_v2.Services.AccountingService(db))
                        {
                            accService.GenerateEntryForReceipt(receipt.Id);
                        }
                    }
                    catch { /* فشل الترحيل لا يلغي نجاح عملية السداد */ }

                    return Ok(new SadadPaymentResponse { Status = "Success", ReceiptNumber = receipt.Id.ToString() });
                }
                catch (Exception ex)
                {
                    if (transaction != null) transaction.Rollback();
                    return Ok(new SadadPaymentResponse { Status = "Error", ErrorCode = "500", ErrorMessage = "حدث خطأ فني أثناء معالجة العملية: " + ex.Message });
                }
            }
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}