using BarManagementSystem_v2.Helpers;
using BarManagementSystem_v2.Models;
using BarManagementSystem_v2.Areas.Admin.ViewModels;
using BarManagementSystem_v2.Services;
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using System.IO;
using System.Collections.Generic;
using System.Web;

namespace BarManagementSystem_v2.Areas.Admin.Controllers
{
    [Authorize]
    public class SupervisorChangeRequestsController : BaseController
    {
        private readonly ApplicationDbContext db = new ApplicationDbContext();

        // ==================================================================
        // 1. القائمة الرئيسية للطلبات
        // ==================================================================
        public ActionResult Index()
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View")) return RedirectToAction("AccessDenied", "AdminLogin");

            var requests = db.SupervisorChangeRequests
                .Include(r => r.Trainee)
                .Include(r => r.OldSupervisor)
                .Include(r => r.NewSupervisor)
                .OrderByDescending(r => r.RequestDate)
                .ToList();
            return View(requests);
        }

        // ==================================================================
        // 2. اختيار متدرب لتقديم الطلب
        // ==================================================================
        public ActionResult SelectTrainee()
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            var trainees = db.GraduateApplications
                .Include(a => a.ApplicationStatus)
                .Where(a => a.ApplicationStatus.Name == "متدرب مقيد" || a.ApplicationStatus.Name == "متدرب موقوف")
                .OrderBy(a => a.ArabicName)
                .ToList();
            return View(trainees);
        }

        // ==================================================================
        // 3. تقديم طلب جديد (نقل / وقف / استكمال)
        // ==================================================================
        public ActionResult Create(int? traineeId)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (traineeId == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var trainee = db.GraduateApplications
                            .Include(t => t.ApplicationStatus)
                            .Include(t => t.Supervisor)
                            .FirstOrDefault(t => t.Id == traineeId);

            if (trainee == null) return HttpNotFound();

            if (trainee.ApplicationStatus.Name != "متدرب مقيد" && trainee.ApplicationStatus.Name != "متدرب موقوف")
            {
                TempData["ErrorMessage"] = "لا يمكن تقديم طلب لهذا المتدرب، حالته الحالية لا تسمح بذلك.";
                return RedirectToAction("Details", "GraduateApplications", new { id = traineeId });
            }

            var viewModel = new SupervisorRequestViewModel
            {
                TraineeId = trainee.Id,
                TraineeName = trainee.ArabicName,
                CurrentSupervisorName = trainee.Supervisor?.ArabicName ?? "لا يوجد"
            };
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(SupervisorRequestViewModel viewModel)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_Edit")) return RedirectToAction("AccessDenied", "AdminLogin");

            // --- التحقق من المدخلات الأساسية ---
            if (string.IsNullOrEmpty(viewModel.RequestType))
            {
                ModelState.AddModelError("RequestType", "الرجاء اختيار نوع الطلب.");
            }
            else if (viewModel.RequestType == "نقل")
            {
                if (!viewModel.NewSupervisorId.HasValue || viewModel.NewSupervisorId <= 0)
                    ModelState.AddModelError("SupervisorSearch", "اختيار المشرف الجديد مطلوب لطلب النقل.");
                // يمكن إزالة هذا الشرط إذا كان المرفق اختيارياً في بعض الحالات
                if (viewModel.NewSupervisorApprovalFile == null || viewModel.NewSupervisorApprovalFile.ContentLength == 0)
                    ModelState.AddModelError("NewSupervisorApprovalFile", "مرفق موافقة المشرف الجديد مطلوب لطلب النقل.");
            }

            if (ModelState.IsValid)
            {
                var trainee = db.GraduateApplications.Find(viewModel.TraineeId);
                if (trainee == null) return HttpNotFound();

                FeeType requiredFeeType = (viewModel.RequestType == "نقل")
                    ? db.FeeTypes.FirstOrDefault(f => f.IsActive && f.Name.Contains("نقل إشراف"))
                    : (viewModel.RequestType == "استكمال" ? db.FeeTypes.FirstOrDefault(f => f.IsActive && f.Name.Contains("استئناف تدريب")) : null);

                // 💡 التعديل: تأمين القيم لعدم الوقوع في فخ الـ Null Validation
                var request = new SupervisorChangeRequest
                {
                    TraineeId = viewModel.TraineeId,
                    RequestType = viewModel.RequestType ?? "غير محدد",
                    RequestDate = DateTime.Now,
                    OldSupervisorId = trainee.SupervisorId,
                    NewSupervisorId = (viewModel.RequestType != "وقف") ? viewModel.NewSupervisorId : null,
                    CommitteeNotes = string.IsNullOrEmpty(viewModel.Reason) ? "-" : viewModel.Reason,
                    Status = viewModel.DeferPayment ? "قيد المراجعة (دفع مؤجل)" : "قيد المراجعة"
                };

                if (viewModel.OldSupervisorApprovalFile != null) request.OldSupervisorApprovalPath = SaveFile(viewModel.OldSupervisorApprovalFile, trainee.Id);
                if (viewModel.NewSupervisorApprovalFile != null) request.NewSupervisorApprovalPath = SaveFile(viewModel.NewSupervisorApprovalFile, trainee.Id);

 

                // 1. إضافة الطلب للذاكرة
                db.SupervisorChangeRequests.Add(request);

                // 2. تجهيز الفاتورة (إن وجدت) وإضافتها للذاكرة
                PaymentVoucher voucher = null;
                if (requiredFeeType != null && !viewModel.DeferPayment)
                {
                    voucher = CreatePaymentVoucher(trainee.Id, trainee.ArabicName, requiredFeeType.Id, $"رسوم {viewModel.RequestType} للمتدرب {trainee.ArabicName}");
                    if (voucher != null)
                    {
                        db.PaymentVouchers.Add(voucher);
                    }
                }

                // 3. عملية الحفظ الموحدة والآمنة
                try
                {
                    // حفظ الكيانات الأولى للحصول على الـ IDs
                    db.SaveChanges();

                    // 4. ربط الـ ID للفاتورة بالطلب بعد إنشائها
                    if (voucher != null)
                    {
                        request.PaymentVoucherId = voucher.Id;
                        db.Entry(request).State = EntityState.Modified;
                        db.SaveChanges(); // حفظ التعديل
                    }

                    TempData["SuccessMessage"] = "تم تقديم الطلب بنجاح.";

                    // إذا كان هناك فاتورة، نوجهه لطباعتها، وإلا لقائمة الطلبات
                    if (voucher != null) return RedirectToAction("PrintVoucher", "PaymentVouchers", new { area = "Admin", id = voucher.Id });

                    return RedirectToAction("Index");
                }
                // 💡 الصيد الذكي لأخطاء الـ Validation
                catch (System.Data.Entity.Validation.DbEntityValidationException ex)
                {
                    string errorMessages = string.Join(" | ", ex.EntityValidationErrors.SelectMany(x => x.ValidationErrors).Select(x => x.PropertyName + ": " + x.ErrorMessage));
                    ModelState.AddModelError("", "خطأ في حفظ البيانات: " + errorMessages);
                    viewModel.TraineeName = trainee.ArabicName;
                    return View(viewModel);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "حدث خطأ غير متوقع: " + (ex.InnerException?.Message ?? ex.Message));
                    viewModel.TraineeName = trainee.ArabicName;
                    return View(viewModel);
                }

                
            }

            // إعادة تحميل اسم المتدرب في حال فشل الـ Validation العادي
            var originalTrainee = db.GraduateApplications.Find(viewModel.TraineeId);
            viewModel.TraineeName = originalTrainee?.ArabicName ?? viewModel.TraineeName;
            return View(viewModel);
        }

        // ==================================================================
        // 4. مراجعة وقرارات اللجنة
        // ==================================================================
        public ActionResult CommitteeReview()
        {
            if (!PermissionHelper.HasPermission("Committee_FinalApprove")) return RedirectToAction("AccessDenied", "AdminLogin");

            var pendingRequests = db.SupervisorChangeRequests
                .Include(r => r.Trainee.Supervisor)
                .Include(r => r.NewSupervisor)
                .Where(r => r.Status == "قيد المراجعة" ||
                            r.Status == "قيد المراجعة (دفع مؤجل)" ||
                            r.Status == "بانتظار دفع الرسوم")
                .OrderBy(r => r.RequestDate)
                .ToList();
            return View(pendingRequests);
        }

        public ActionResult RequestDetails(int? id)
        {
            if (!PermissionHelper.HasPermission("Committee_FinalApprove")) return RedirectToAction("AccessDenied", "AdminLogin");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var request = db.SupervisorChangeRequests
                .Include(r => r.Trainee.Supervisor)
                .Include(r => r.Trainee.ApplicationStatus)
                .Include(r => r.NewSupervisor)
                .FirstOrDefault(r => r.Id == id);

            if (request == null) return HttpNotFound();

            if (request.Status == "معتمد" || request.Status == "مرفوض")
            {
                TempData["InfoMessage"] = "لقد تمت معالجة هذا الطلب مسبقاً.";
            }

            ViewBag.Request = request;
            ViewBag.Trainee = request.Trainee;

            return View(request);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RejectRequest(int id, string committeeNotes)
        {
            if (!PermissionHelper.HasPermission("Committee_FinalApprove")) return RedirectToAction("AccessDenied", "AdminLogin");

            var request = db.SupervisorChangeRequests.Include(r => r.PaymentVoucher).FirstOrDefault(r => r.Id == id);
            if (request == null) return HttpNotFound();

            // الحماية الأمنية: منع الرفض إذا تم الدفع فعلياً
            if (request.PaymentVoucher != null && request.PaymentVoucher.Status == "مسدد")
            {
                TempData["ErrorMessage"] = "لا يمكن رفض الطلب لأن المتدرب قد قام بسداد الرسوم فعلياً. يرجى معالجة القسيمة المالية أولاً (تسوية/إلغاء) قبل رفض الطلب.";
                return RedirectToAction("RequestDetails", new { id = id });
            }

            request.Status = "مرفوض";
            request.CommitteeNotes = committeeNotes;
            request.DecisionDate = DateTime.Now;
            db.Entry(request).State = EntityState.Modified;

            if (request.Status.Contains("دفع مؤجل"))
            {
                var deferredFee = db.DeferredFees
                    .Include(d => d.FeeType)
                    .FirstOrDefault(d => d.GraduateApplicationId == request.TraineeId &&
                                         d.IsCharged == false &&
                                         d.FeeType.Name.Contains(request.RequestType));

                if (deferredFee != null)
                {
                    db.DeferredFees.Remove(deferredFee);
                }
            }

            // إلغاء القسيمة المالية التابعة إن وجدت ولم تُسدد
            if (request.PaymentVoucher != null && request.PaymentVoucher.Status != "مسدد")
            {
                request.PaymentVoucher.Status = "ملغى";
                db.Entry(request.PaymentVoucher).State = EntityState.Modified;
            }

            db.SaveChanges();
            AuditService.LogAction("Reject Request", "SupervisorChangeRequests", $"Rejected request ID: {id}");
            TempData["InfoMessage"] = "تم رفض الطلب بنجاح وتم إلغاء المطالبات المالية المرتبطة به.";

            return RedirectToAction("CommitteeReview");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApproveStopRequest(int id, string committeeNotes)
        {
            if (!PermissionHelper.HasPermission("Committee_FinalApprove")) return RedirectToAction("AccessDenied", "AdminLogin");

            var request = db.SupervisorChangeRequests.Include(r => r.Trainee).FirstOrDefault(r => r.Id == id);
            if (request == null || (!request.RequestType.Contains("وقف"))) return HttpNotFound();

            if (request.Status != "قيد المراجعة")
            {
                TempData["ErrorMessage"] = "لا يمكن الموافقة على هذا الطلب لأنه ليس قيد المراجعة.";
                return RedirectToAction("CommitteeReview");
            }

            var stoppedStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "متدرب موقوف");

            // تطبيق الوقف
            request.Trainee.ApplicationStatusId = stoppedStatus.Id;
            request.Trainee.SupervisorId = null; // إزالة المشرف
            db.Entry(request.Trainee).State = EntityState.Modified;

            request.Status = "معتمد";
            request.CommitteeNotes = committeeNotes;
            request.DecisionDate = DateTime.Now;
            db.Entry(request).State = EntityState.Modified;

            var suspension = new TraineeSuspension
            {
                GraduateApplicationId = request.TraineeId,
                Reason = "موافقة لجنة على طلب وقف تدريب رقم " + request.Id + ". " + committeeNotes,
                SuspensionStartDate = DateTime.Now,
                SuspensionEndDate = null,
                DecisionDate = DateTime.Now,
                CreatedByUserId = (int)Session["UserId"],
                Status = "معتمد"
            };
            db.TraineeSuspensions.Add(suspension);

            db.SaveChanges();
            AuditService.LogAction("Approve Stop Request", "SupervisorChangeRequests", $"Approved stop request ID: {id}");
            TempData["SuccessMessage"] = "تم اعتماد طلب وقف التدريب وتغيير حالة المتدرب إلى (موقوف).";

            return RedirectToAction("CommitteeReview");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApproveTransferRequest(int id, string committeeNotes)
        {
            if (!PermissionHelper.HasPermission("Committee_FinalApprove")) return RedirectToAction("AccessDenied", "AdminLogin");

            var request = db.SupervisorChangeRequests.Include(r => r.Trainee).FirstOrDefault(r => r.Id == id);

            if (request == null || (!request.RequestType.Contains("نقل"))) return HttpNotFound();

            if (!request.NewSupervisorId.HasValue)
            {
                TempData["ErrorMessage"] = "خطأ: لا يمكن الموافقة على طلب النقل لعدم تحديد مشرف جديد.";
                return RedirectToAction("RequestDetails", new { id = id });
            }

            if (request.Status != "قيد المراجعة" && request.Status != "قيد المراجعة (دفع مؤجل)")
            {
                TempData["ErrorMessage"] = "لا يمكن الموافقة على هذا الطلب لأنه ليس قيد المراجعة.";
                return RedirectToAction("CommitteeReview");
            }

            var history = new SupervisorHistory
            {
                GraduateApplicationId = request.TraineeId,
                OldSupervisorId = request.Trainee.SupervisorId,
                NewSupervisorId = request.NewSupervisorId.Value,
                ChangeDate = DateTime.Now
            };
            db.SupervisorHistories.Add(history);

            request.Trainee.SupervisorId = request.NewSupervisorId;
            db.Entry(request.Trainee).State = EntityState.Modified;

            request.Status = "معتمد";
            request.CommitteeNotes = committeeNotes;
            request.DecisionDate = DateTime.Now;
            db.Entry(request).State = EntityState.Modified;

            db.SaveChanges();
            AuditService.LogAction("Approve Transfer Request", "SupervisorChangeRequests", $"Approved transfer request ID: {id}");
            TempData["SuccessMessage"] = "تم اعتماد طلب نقل الإشراف بنجاح.";

            return RedirectToAction("CommitteeReview");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApproveResumeRequest(int id)
        {
            if (!PermissionHelper.HasPermission("Committee_FinalApprove")) return RedirectToAction("AccessDenied", "AdminLogin");

            var resumeRequest = db.SupervisorChangeRequests.Find(id);

            if (resumeRequest == null || (!resumeRequest.RequestType.Contains("استكمال") && !resumeRequest.RequestType.Contains("استئناف")))
            {
                return HttpNotFound("الطلب غير موجود أو ليس طلب استئناف.");
            }

            if (resumeRequest.Status != "قيد المراجعة" && resumeRequest.Status != "قيد المراجعة (دفع مؤجل)")
            {
                TempData["ErrorMessage"] = "لا يمكن الموافقة على هذا الطلب لأنه ليس قيد المراجعة.";
                return RedirectToAction("CommitteeReview");
            }

            var trainee = db.GraduateApplications
                            .Include(g => g.ApplicationStatus)
                            .FirstOrDefault(g => g.Id == resumeRequest.TraineeId);

            if (trainee == null || trainee.ApplicationStatus.Name != "متدرب موقوف")
            {
                TempData["ErrorMessage"] = "لا يمكن استئناف تدريب هذا المتدرب لأنه ليس في حالة (متدرب موقوف).";
                return RedirectToAction("CommitteeReview");
            }

            var activeSuspension = db.TraineeSuspensions
                .Where(s => s.GraduateApplicationId == trainee.Id &&
                            s.Status == "معتمد" &&
                            s.SuspensionEndDate == null)
                .OrderByDescending(s => s.SuspensionStartDate)
                .FirstOrDefault();

            try
            {
                if (activeSuspension != null)
                {
                    activeSuspension.SuspensionEndDate = DateTime.Now;
                    activeSuspension.Status = "منتهية";
                    db.Entry(activeSuspension).State = EntityState.Modified;
                }

                var activeStatus = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "متدرب مقيد");
                trainee.ApplicationStatusId = activeStatus.Id;

                if (resumeRequest.NewSupervisorId.HasValue)
                {
                    trainee.SupervisorId = resumeRequest.NewSupervisorId;
                }

                db.Entry(trainee).State = EntityState.Modified;

                resumeRequest.Status = "معتمد";
                resumeRequest.DecisionDate = DateTime.Now;
                db.Entry(resumeRequest).State = EntityState.Modified;

                db.SaveChanges();
                AuditService.LogAction("Approve Resume Request", "SupervisorChangeRequests", $"Approved resume request ID: {id}");
                TempData["SuccessMessage"] = "تم اعتماد طلب الاستئناف وتغيير حالة المتدرب إلى (مقيد).";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "حدث خطأ: " + ex.Message;
            }

            return RedirectToAction("CommitteeReview");
        }

        // ==================================================================
        // 5. دوال مساعدة (Helpers)
        // ==================================================================
        public ActionResult GetRequestAttachment(int id, string type)
        {
            if (!PermissionHelper.HasPermission("GraduateApplications_View")) return RedirectToAction("AccessDenied", "AdminLogin");

            var request = db.SupervisorChangeRequests.Find(id);
            if (request == null) return HttpNotFound("الطلب غير موجود.");

            string filePath = null;
            if (type?.ToLower() == "old" && !string.IsNullOrEmpty(request.OldSupervisorApprovalPath))
                filePath = request.OldSupervisorApprovalPath;
            else if (type?.ToLower() == "new" && !string.IsNullOrEmpty(request.NewSupervisorApprovalPath))
                filePath = request.NewSupervisorApprovalPath;

            if (string.IsNullOrEmpty(filePath)) return HttpNotFound("مسار الملف غير محدد.");

            string physicalPath = Server.MapPath(filePath);
            if (!System.IO.File.Exists(physicalPath)) return HttpNotFound("الملف غير موجود على الخادم.");

            string contentType = MimeMapping.GetMimeMapping(physicalPath);
            return File(System.IO.File.ReadAllBytes(physicalPath), contentType);
        }

        // 💡 دالة البحث الذكي للموظف (تستثني المشرفين المكتملين للنصاب)
        // 💡 دالة البحث الذكي للموظف (تم إصلاح حقول البحث برقم العضوية والهوية)
        [HttpGet]
        public ActionResult SearchSupervisors(string term)
        {
            if (string.IsNullOrWhiteSpace(term)) return Json(new List<object>(), JsonRequestBehavior.AllowGet);

            var practicingStatusId = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "محامي مزاول")?.Id;
            var activeTraineeStatusId = db.ApplicationStatuses.FirstOrDefault(s => s.Name == "متدرب مقيد")?.Id;

            if (practicingStatusId == null || activeTraineeStatusId == null)
                return Json(new List<object>(), JsonRequestBehavior.AllowGet);

            var fiveYearsAgo = DateTime.Now.AddYears(-5);

            var supervisorsQuery = db.GraduateApplications
                .Where(s => s.ApplicationStatusId == practicingStatusId)
                .Where(s => s.PracticeStartDate != null && s.PracticeStartDate <= fiveYearsAgo)
                // 💡      البحث بالاسم، أو الهوية، أو رقم العضوية للمحامي  
                .Where(s => s.ArabicName.Contains(term) ||
                            s.NationalIdNumber.Contains(term) ||
                            s.MembershipId.Contains(term)  )
                .ToList(); // سحب البيانات للذاكرة

            var result = new List<object>();

            foreach (var s in supervisorsQuery)
            {
                // حساب عدد المتدربين النشطين
                int activeCount = db.GraduateApplications.Count(a => a.SupervisorId == s.Id && a.ApplicationStatusId == activeTraineeStatusId);

                if (activeCount < 2)
                {
                    // تحديد رقم العضوية المتاح للعرض
                    string memNo = !string.IsNullOrEmpty(s.MembershipId) ? s.MembershipId : s.TraineeSerialNo;

                    result.Add(new
                    {
                        id = s.Id,
                        label = $"{s.ArabicName} (عضوية: {memNo})", // 💡 إظهار رقم العضوية الحقيقي في القائمة
                        value = s.ArabicName
                    });
                }
            }

            return Json(result.Take(15), JsonRequestBehavior.AllowGet);
        }

        private string SaveFile(HttpPostedFileBase file, int traineeId)
        {
            if (file == null || file.ContentLength == 0) return null;
            var directoryPath = Server.MapPath($"~/Uploads/SupervisorRequests/{traineeId}");
            if (!Directory.Exists(directoryPath)) Directory.CreateDirectory(directoryPath);
            var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
            var path = Path.Combine(directoryPath, fileName);
            file.SaveAs(path);
            return $"/Uploads/SupervisorRequests/{traineeId}/{fileName}";
        }

        // 💡 تمرير اسم المتدرب لحفظه في CheckNumber لتجنب Validation Error
 
        private PaymentVoucher CreatePaymentVoucher(int traineeId, string traineeName, int feeTypeId, string description)
        {
            try
            {
                var feeType = db.FeeTypes.Find(feeTypeId);
                if (feeType == null) return null;

                var bankId = feeType.BankAccountId > 0 ? feeType.BankAccountId : db.BankAccounts.FirstOrDefault()?.Id ?? 1;

                // تنظيف الاسم لتجنب أخطاء الطول الزائد في الحقول
                string safeName = string.IsNullOrEmpty(traineeName) ? "غير محدد" : traineeName;
                if (safeName.Length > 50) safeName = safeName.Substring(0, 50);

                string safeUserName = Session["FullName"] as string ?? "SystemAdmin";
                if (safeUserName.Length > 50) safeUserName = safeUserName.Substring(0, 50);

                var voucher = new PaymentVoucher
                {
                    GraduateApplicationId = traineeId,
                    IssueDate = DateTime.Now,
                    ExpiryDate = DateTime.Now.AddDays(7),
                    Status = "صادر",
                    TotalAmount = feeType.DefaultAmount,
                    IssuedByUserId = Session["UserId"] != null ? (int)Session["UserId"] : 1,
                    IssuedByUserName = safeUserName,
                    CheckNumber = safeName,
                    PaymentMethod = "نقدي", // 👈 إضافة PaymentMethod الافتراضية، غالباً هي سبب الخطأ!
                    VoucherDetails = new List<VoucherDetail>
                    {
                        new VoucherDetail
                        {
                            FeeTypeId = feeTypeId,
                            Amount = feeType.DefaultAmount,
                            BankAccountId = bankId,
                            Description = description.Length > 200 ? description.Substring(0, 200) : description // تأمين الوصف
                        }
                    }
                };

                return voucher;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating voucher: {ex.Message}");
                return null;
            }
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}