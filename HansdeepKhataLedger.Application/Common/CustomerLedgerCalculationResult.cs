using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HansdeepKhataLedger.Application.Common
{
    public class CustomerLedgerCalculationResult
    {
        public decimal CurrentBalance { get; set; }

        public decimal OpeningBalance { get; set; }

        public List<LedgerEntryBalanceDto> Entries { get; set; }
            = new();
    }
    public class LedgerEntryBalanceDto
    {
        public int Id { get; set; }

        public DateTime EntryDate { get; set; }

        public Domain.Enums.LedgerEntryType EntryType { get; set; }

        public decimal Amount { get; set; }

        public string? Description { get; set; }

        public decimal RunningBalance { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
