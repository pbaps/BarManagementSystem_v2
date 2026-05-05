using System;
using System.Web;

namespace BarManagementSystem_v2.Helpers
{
    public static class FileSecurityHelper
    {
        public static bool IsSafeImageOrPdf(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0) return false;

            // قراءة أول 4 بايتات من الملف (وهي البصمة السحرية التي تحدد نوعه الفعلي)
            byte[] buffer = new byte[4];
            file.InputStream.Read(buffer, 0, 4);

            // إرجاع مؤشر القراءة للبداية حتى يتم حفظ الملف بشكل صحيح لاحقاً
            file.InputStream.Position = 0;

            string header = BitConverter.ToString(buffer).Replace("-", string.Empty);

            // التحقق من البصمة السحرية (Magic Bytes)
            // PDF: 25-50-44-46 (%PDF)
            // JPEG/JPG: FF-D8-FF
            // PNG: 89-50-4E-47
            if (header.StartsWith("25504446") ||
                header.StartsWith("FFD8FF") ||
                header.StartsWith("89504E47"))
            {
                return true;
            }

            return false;
        }
    }
}