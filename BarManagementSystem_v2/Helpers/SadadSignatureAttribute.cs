using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;

namespace BarManagementSystem_v2.Helpers
{
    public class SadadSignatureAttribute : ActionFilterAttribute
    {
        // 💡 هذا المفتاح السري ستزودك به سلطة النقد (يجب وضعه في Web.config لاحقاً للأمان)
        private const string SharedSecretKey = "YOUR_SADAD_SECRET_KEY_HERE";

        public override void OnActionExecuting(HttpActionContext actionContext)
        {
            var request = actionContext.Request;

            // 1. جلب التوقيع المرسل من سداد في الـ Header
            if (!request.Headers.Contains("X-Sadad-Signature"))
            {
                actionContext.Response = request.CreateErrorResponse(HttpStatusCode.Unauthorized, "Missing Digital Signature.");
                return;
            }

            string providedSignature = request.Headers.GetValues("X-Sadad-Signature").First();

            // 2. قراءة محتوى الطلب (JSON Body)
            string requestBody = request.Content.ReadAsStringAsync().Result;

            // 3. حساب التوقيع الخاص بنا ومقارنته
            string calculatedSignature = GenerateHMACSHA256(requestBody, SharedSecretKey);

            if (providedSignature != calculatedSignature)
            {
                // إذا لم يتطابق التوقيع، نرفض الطلب فوراً (محاولة اختراق أو تلاعب)
                actionContext.Response = request.CreateErrorResponse(HttpStatusCode.Unauthorized, "Invalid Digital Signature.");
                return;
            }

            base.OnActionExecuting(actionContext);
        }

        private string GenerateHMACSHA256(string data, string key)
        {
            var keyBytes = Encoding.UTF8.GetBytes(key);
            var dataBytes = Encoding.UTF8.GetBytes(data);

            using (var hmac = new HMACSHA256(keyBytes))
            {
                var hashBytes = hmac.ComputeHash(dataBytes);
                return Convert.ToBase64String(hashBytes); // إرجاع التشفير كـ Base64
            }
        }
    }
}