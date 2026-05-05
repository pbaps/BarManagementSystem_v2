namespace BarManagementSystem_v2.Areas.Admin.ViewModels
{
    public class LawyerStampShareViewModel
    {
        public int LawyerId { get; set; }
        public string LawyerName { get; set; }
        public string IdentificationNumber { get; set; }

        public string BankName { get; set; }
        public string BankBranch { get; set; }
        public string AccountNumber { get; set; }
        public string Iban { get; set; }

        public int TransactionCount { get; set; }
        public decimal TotalAmount { get; set; }
        public string CurrencySymbol { get; set; } = "₪";
    }
}