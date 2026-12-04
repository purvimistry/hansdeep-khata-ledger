using HansdeepKhataLedger.Application.Common;
using HansdeepKhataLedger.Application.Interfaces.Services;
using HansdeepKhataLedger.Domain.Entities;
using HansdeepKhataLedger.Domain.Enums;
using HansdeepKhataLedger.Web.Models.Ledger;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace HansdeepKhataLedger.Web.Controllers
{
    [Authorize]
    public class LedgerController : Controller
    {
        private readonly ILedgerService _ledgerService;
        private readonly ICustomerService _customerService;

        public LedgerController(ILedgerService ledgerService,ICustomerService customerService)
        {
            _ledgerService = ledgerService;
            _customerService = customerService;
        }
        [HttpGet]
        public async Task<IActionResult> Index(int customerId, DateTime? startDate,DateTime? endDate)
        {
            var customer = await _customerService.GetCustomerByIdAsync(customerId);

            if (customer == null)
                return NotFound();

            var entries = await _ledgerService.GetCustomerLedgerAsync(customerId);

            var orderedEntries = entries
                .OrderBy(e => e.EntryDate)
                .ThenBy(e => e.Id)
                .ToList();

            // Always calculate the customer's full current balance.
            var currentBalance = orderedEntries.Sum(e =>
                e.EntryType == LedgerEntryType.Borrow
                    ? e.Amount
                    : -e.Amount);

            // Validate the selected date range.
            if (startDate.HasValue && endDate.HasValue &&
                startDate.Value.Date > endDate.Value.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Start date cannot be later than end date.");

                var invalidModel = new CustomerLedgerViewModel
                {
                    CustomerId = customer.Id,
                    CustomerName = customer.FullName,
                    MobileNumber = customer.MobileNumber ?? string.Empty,
                    VillageName = customer.Village.Name ?? string.Empty,
                    AreaName = customer.Area?.Name,
                    CurrentBalance = currentBalance,
                    StartDate = startDate,
                    EndDate = endDate,
                    Entries = new List<LedgerEntryViewModel>()
                };

                return View(invalidModel);
            }

            // Calculate balance before the selected start date.
            var openingBalance = startDate.HasValue
                ? orderedEntries
                    .Where(e => e.EntryDate.Date < startDate.Value.Date)
                    .Sum(e => e.EntryType == LedgerEntryType.Borrow
                        ? e.Amount
                        : -e.Amount)
                : 0m;

            var filteredEntries = orderedEntries.AsEnumerable();

            if (startDate.HasValue)
            {
                filteredEntries = filteredEntries.Where(e =>
                    e.EntryDate.Date >= startDate.Value.Date);
            }

            if (endDate.HasValue)
            {
                filteredEntries = filteredEntries.Where(e =>
                    e.EntryDate.Date < endDate.Value.Date.AddDays(1));
            }

            var runningBalance = openingBalance;

            var entryViewModels = filteredEntries.Select(entry =>
            {
                if (entry.EntryType == LedgerEntryType.Borrow)
                    runningBalance += entry.Amount;
                else if (entry.EntryType == LedgerEntryType.Payment)
                    runningBalance -= entry.Amount;

                return new LedgerEntryViewModel
                {
                    Id = entry.Id,
                    EntryDate = entry.EntryDate,
                    EntryType = entry.EntryType,
                    Amount = entry.Amount,
                    Description = entry.Description,
                    RunningBalance = runningBalance
                };
            }).ToList();

            var model = new CustomerLedgerViewModel
            {
                CustomerId = customer.Id,
                CustomerName = customer.FullName,
                MobileNumber = customer.MobileNumber ?? string.Empty,
                VillageName = customer.Village.Name ?? string.Empty,
                AreaName = customer.Area?.Name,
                CurrentBalance = currentBalance,
                StartDate = startDate,
                EndDate = endDate,
                OpeningBalance = openingBalance,
                Entries = entryViewModels
            };

            return View(model);
        }
        [HttpGet]
        public async Task<IActionResult> Create(int customerId)
        {
            var customer = await _customerService.GetCustomerByIdAsync(customerId);
            if(customer == null)
                return NotFound();

            var model = new LedgerEntryCreateViewModel
            {
                CustomerId = customerId,
                EntryDate = IndiaTime.Now
            };
            ViewBag.CustomerName = customer.FullName;
            return View(model);
        }
        [HttpPost]
        public async Task<IActionResult> Create(LedgerEntryCreateViewModel model)
        {
            if(!ModelState.IsValid)
            {
                var customer = await _customerService.GetCustomerByIdAsync(model.CustomerId);
                if(customer == null)
                {
                    return NotFound();
                }
                ViewBag.CustomerName = customer.FullName;
                return View(model);
            }

            var ledgerEntry = new LedgerEntry
            {
                CustomerId = model.CustomerId,
                EntryType = model.EntryType,
                Amount = model.Amount,
                EntryDate = model.EntryDate,
                Description = model.Description
            };

            await _ledgerService.AddLedgerEntryAsync(ledgerEntry);
            TempData["Success"] = "Ledger entry added successfully.";
            return RedirectToAction(
                nameof(Index),
                new { customerId = model.CustomerId });
        }
    }
}
