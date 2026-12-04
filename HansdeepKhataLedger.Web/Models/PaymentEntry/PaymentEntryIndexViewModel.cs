using HansdeepKhataLedger.Application.Common;
using HansdeepKhataLedger.Domain.Entities;

namespace HansdeepKhataLedger.Web.Models.PaymentEntry
{
    public class PaymentEntryIndexViewModel
    {
        public PagedResult<LedgerEntry> PaymentEntries { get; set; } = new();

        public string? SearchTerm { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public decimal TotalPaymentAmount { get; set; }
    }
}
