using HansdeepKhataLedger.Application.Common;
using HansdeepKhataLedger.Domain.Entities;

namespace HansdeepKhataLedger.Web.Models.CreditEntry
{
    public class CreditEntryIndexViewModel
    {
        public PagedResult<LedgerEntry> CreditEntries { get; set; } = new();

        public string? SearchTerm { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public decimal TotalCreditAmount { get; set; }
    }
}
