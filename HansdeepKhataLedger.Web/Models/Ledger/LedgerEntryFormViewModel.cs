using HansdeepKhataLedger.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace HansdeepKhataLedger.Web.Models.Ledger
{
    public class LedgerEntryFormViewModel
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
        [Required]
        public LedgerEntryType EntryType { get; set; }
        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }
        [Required]
        public DateTime EntryDate { get; set; }
        [StringLength(500)]
        public string? Description { get; set; }
    }
}
