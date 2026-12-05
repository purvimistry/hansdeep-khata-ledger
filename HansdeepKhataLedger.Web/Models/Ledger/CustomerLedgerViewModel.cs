using HansdeepKhataLedger.Application.Common;
using HansdeepKhataLedger.Domain.Enums;

namespace HansdeepKhataLedger.Web.Models.Ledger
{
    public class CustomerLedgerViewModel
    {
        public int CustomerId { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string MobileNumber { get; set; } = string.Empty;

        public string VillageName { get; set; } = string.Empty;

        public string? AreaName { get; set; }

        public decimal CurrentBalance { get; set; }
        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public decimal OpeningBalance { get; set; }

        public PagedResult<LedgerEntryViewModel> Entries { get; set; } = new();
        public LedgerEntryType? EntryType { get; set; }

    }
}
