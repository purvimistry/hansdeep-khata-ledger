using HansdeepKhataLedger.Application.Common;
using HansdeepKhataLedger.Application.Interfaces.Repositories;
using HansdeepKhataLedger.Application.Interfaces.Services;
using HansdeepKhataLedger.Domain.Entities;
using HansdeepKhataLedger.Domain.Entities.Common.Reports;
using HansdeepKhataLedger.Domain.Enums;
using HansdeepKhataLedger.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HansdeepKhataLedger.Infrastructure.Services
{
    public class LedgerService : ILedgerService
    {
        private readonly AppDbContext _dbContext;
        private readonly ILedgerRepository _ledgerRepository;
        private readonly ICurrentUserService _currentUserService;
        public LedgerService(AppDbContext dbContext,ILedgerRepository ledgerRepository,ICurrentUserService currentUserService)
        {
            _dbContext = dbContext; 
            _ledgerRepository = ledgerRepository;
            _currentUserService = currentUserService;
        }
        public async Task<List<LedgerEntry>> GetCustomerLedgerAsync(int customerId)
        {
            return await _ledgerRepository.GetByCustomerIdAsync(customerId);
        }
        public async Task AddLedgerEntryAsync(LedgerEntry ledgerEntry)
        {
            var customerExists = await _dbContext.Customers
                    .AnyAsync(c =>
                        c.Id == ledgerEntry.CustomerId &&
                        c.IsActive && !c.IsDeleted);
            
            if (!customerExists)
                throw new ArgumentException("Customer does not exist or is inactive.");

            if (ledgerEntry.Amount <= 0)
                throw new ArgumentException("Transaction amount must be greater than zero.");

            if (ledgerEntry.Description?.Length > 500)
                throw new ArgumentException("Description cannot exceed 500 characters.");

            if (!Enum.IsDefined(typeof(LedgerEntryType), ledgerEntry.EntryType))
                throw new ArgumentException("Invalid transaction type.");

            if (ledgerEntry.EntryDate == default || ledgerEntry.EntryDate.Date > IndiaTime.Today)
                throw new ArgumentException("Invalid transaction date.");


            ledgerEntry.CreatedAt = IndiaTime.Now;
            ledgerEntry.CreatedByUserId = _currentUserService.UserId;

            await _ledgerRepository.AddAsync(ledgerEntry);
            await _dbContext.SaveChangesAsync();
        }
        public async Task<LedgerEntry?> GetLedgerEntryByIdAsync(int id)
        {
            return await _ledgerRepository.GetByIdAsync(id);
        }
        public async Task UpdateLedgerEntryAsync(LedgerEntry ledgerEntry)
        {
            if (ledgerEntry.Amount <= 0)
                throw new ArgumentException("Transaction amount must be greater than zero.");

            if (ledgerEntry.Description?.Length > 500)
                throw new ArgumentException("Description cannot exceed 500 characters.");

            if (!Enum.IsDefined(typeof(LedgerEntryType), ledgerEntry.EntryType))
                throw new ArgumentException("Invalid transaction type.");

            if (ledgerEntry.EntryDate == default || ledgerEntry.EntryDate.Date > IndiaTime.Today)
                throw new ArgumentException("Invalid transaction date.");

            var existingEntry = await _ledgerRepository.GetByIdAsync(ledgerEntry.Id);

            if (existingEntry == null)
                throw new KeyNotFoundException("Transaction not found.");

            // Update only editable fields.
            existingEntry.EntryType = ledgerEntry.EntryType;
            existingEntry.Amount = ledgerEntry.Amount;
            existingEntry.EntryDate = ledgerEntry.EntryDate;
            existingEntry.Description = ledgerEntry.Description;

            existingEntry.UpdatedAt = IndiaTime.Now;
            existingEntry.UpdatedByUserId = _currentUserService.UserId;

            await _ledgerRepository.UpdateAsync(existingEntry);
            _dbContext.Entry(existingEntry).Property(x => x.RowVersion).OriginalValue = ledgerEntry.RowVersion;
            await _dbContext.SaveChangesAsync();
        }

        public async Task DeleteLedgerEntryAsync(int id, byte[] rowVersion)
        {
            var existingEntry = await _ledgerRepository.GetByIdAsync(id);

            if (existingEntry == null)
                throw new KeyNotFoundException("Transaction not found.");

            existingEntry.IsDeleted = true;
            existingEntry.UpdatedAt = IndiaTime.Now;
            existingEntry.UpdatedByUserId = _currentUserService.UserId;

            await _ledgerRepository.UpdateAsync(existingEntry);

            _dbContext.Entry(existingEntry)
                .Property(x => x.RowVersion)
                .OriginalValue = rowVersion;

            await _dbContext.SaveChangesAsync();
        }
        public async Task<PagedResult<LedgerEntry>> GetCreditEntriesAsync(string? searchTerm,DateTime? startDate,DateTime? endDate,int page,int pageSize)
        {
            return await _ledgerRepository.GetCreditEntriesAsync(searchTerm,startDate,endDate,page,pageSize);
        }
        public async Task<decimal> GetTotalCreditAmountAsync(string? searchTerm,DateTime? startDate,DateTime? endDate)
        {
            return await _ledgerRepository.GetTotalCreditAmountAsync(searchTerm, startDate, endDate);
        }
        public async Task<PagedResult<LedgerEntry>> GetPaymentEntriesAsync(string? searchTerm,DateTime? startDate,DateTime? endDate,int page,int pageSize)
        {
            return await _ledgerRepository.GetPaymentEntriesAsync(searchTerm, startDate, endDate, page, pageSize);
        }
        public async Task<decimal> GetTotalPaymentAmountAsync(string? searchTerm,DateTime? startDate,DateTime? endDate)
        {
            return await _ledgerRepository.GetTotalPaymentAmountAsync(searchTerm, startDate, endDate);
        }
        public async Task<List<CustomerOutstandingReport>> GetCustomerOutstandingReportsAsync(string? searchTerm, DateTime? startDate, DateTime? endDate)
        {
            return await _ledgerRepository.GetCustomerOutstandingReportsAsync(searchTerm, startDate, endDate);
        }
        public async Task<CustomerLedgerCalculationResult>GetCustomerLedgerCalculationAsync(int customerId, DateTime? startDate)
        {
            var entries = await _ledgerRepository.GetByCustomerIdAsync(customerId);

            var orderedEntries = entries
                .OrderBy(e => e.EntryDate)
                .ThenBy(e => e.Id)
                .ToList();

            // Calculate the customer's full current balance.
            var currentBalance = orderedEntries.Sum(e =>
                e.EntryType == LedgerEntryType.Borrow
                    ? e.Amount
                    : -e.Amount);

            // Calculate opening balance before the selected start date.
            var openingBalance = startDate.HasValue
                ? orderedEntries
                    .Where(e => e.EntryDate.Date < startDate.Value.Date)
                    .Sum(e => e.EntryType == LedgerEntryType.Borrow
                        ? e.Amount
                        : -e.Amount)
                : 0m;

            var runningBalance = openingBalance;

            // Calculate running balances for transactions on or after start date.
            var calculatedEntries = orderedEntries
                .Where(e => !startDate.HasValue ||
                            e.EntryDate.Date >= startDate.Value.Date)
                .Select(entry =>
                {
                    runningBalance += entry.EntryType == LedgerEntryType.Borrow
                        ? entry.Amount
                        : -entry.Amount;

                    return new LedgerEntryBalanceDto
                    {
                        Id = entry.Id,
                        EntryDate = entry.EntryDate,
                        EntryType = entry.EntryType,
                        Amount = entry.Amount,
                        Description = entry.Description,
                        RunningBalance = runningBalance,
                        RowVersion = entry.RowVersion
                    };
                })
                .ToList();

            return new CustomerLedgerCalculationResult
            {
                CurrentBalance = currentBalance,
                OpeningBalance = openingBalance,
                Entries = calculatedEntries
            };
        }
    }
}
