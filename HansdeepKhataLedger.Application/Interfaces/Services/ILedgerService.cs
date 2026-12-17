using HansdeepKhataLedger.Application.Common;
using HansdeepKhataLedger.Domain.Entities;
using HansdeepKhataLedger.Domain.Entities.Common.Reports;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HansdeepKhataLedger.Application.Interfaces.Services
{
    public interface ILedgerService
    {
        Task<List<LedgerEntry>> GetCustomerLedgerAsync(int customerId);
        Task AddLedgerEntryAsync(LedgerEntry ledgerEntry);
        Task<LedgerEntry?> GetLedgerEntryByIdAsync(int id);
        Task UpdateLedgerEntryAsync(LedgerEntry ledgerEntry);
        Task DeleteLedgerEntryAsync(int id, byte[] rowVersion);
        Task<PagedResult<LedgerEntry>> GetCreditEntriesAsync(string? searchTerm,DateTime? startDate,DateTime? endDate,int page,int pageSize);
        Task<decimal> GetTotalCreditAmountAsync(string? searchTerm,DateTime? startDate,DateTime? endDate);
        Task<PagedResult<LedgerEntry>> GetPaymentEntriesAsync(string? searchTerm,DateTime? startDate,DateTime? endDate,int page,int pageSize);
        Task<decimal> GetTotalPaymentAmountAsync(string? searchTerm,DateTime? startDate,DateTime? endDate);
        Task<List<CustomerOutstandingReport>> GetCustomerOutstandingReportsAsync(string? searchTerm, DateTime? startDate, DateTime? endDate);
        Task<CustomerLedgerCalculationResult> GetCustomerLedgerCalculationAsync(int customerId, DateTime? startDate);
    }
}
