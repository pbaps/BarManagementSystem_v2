using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Web.Configuration;

namespace BarManagementSystem_v2.Services
{
    public class EmailService
    {
        public static void SendEmail(string toEmail, string subject, string body)
        {
            try
            {
                var fromEmail = WebConfigurationManager.AppSettings["SmtpEmail"];
                var password = WebConfigurationManager.AppSettings["SmtpPassword"];
                var host = WebConfigurationManager.AppSettings["SmtpHost"];
                var port = int.Parse(WebConfigurationManager.AppSettings["SmtpPort"]);

                var smtp = new SmtpClient
                {
                    Host = host,
                    Port = port,
                    EnableSsl = true,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(fromEmail, password)
                };

                using (var message = new MailMessage(fromEmail, toEmail)
                {
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                })
                {
                    smtp.Send(message);
                }
            }
            catch
            {
                // يمكن تسجيل الخطأ هنا
            }
        }

        // أضف هذه الدالة داخل كلاس EmailService
        public static async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            await Task.Run(() =>
            {
                SendEmail(toEmail, subject, body);
            });
        }
    }
}