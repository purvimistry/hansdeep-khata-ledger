using ClosedXML.Excel;
using HansdeepKhataLedger.Application.Common;
using HansdeepKhataLedger.Application.Interfaces.Services;
using HansdeepKhataLedger.Domain.Entities;
using HansdeepKhataLedger.Domain.Enums;
using HansdeepKhataLedger.Web.Models.Ledger;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HansdeepKhataLedger.Web.Controllers
{
    [Authorize(Roles = "Admin")]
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
        public async Task<IActionResult> Index( int customerId, DateTime? startDate, DateTime? endDate, LedgerEntryType? entryType, int page = 1)
        {
            const int pageSize = 10;

            page = Math.Max(1, page);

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

                return View(new CustomerLedgerViewModel
                {
                    CustomerId = customer.Id,
                    CustomerName = customer.FullName,
                    MobileNumber = customer.MobileNumber ?? string.Empty,
                    VillageName = customer.Village.Name ?? string.Empty,
                    AreaName = customer.Area?.Name,
                    CurrentBalance = currentBalance,
                    StartDate = startDate,
                    EndDate = endDate,
                    EntryType = entryType,
                    Entries = new PagedResult<LedgerEntryViewModel>
                    {
                        CurrentPage = page,
                        PageSize = pageSize
                    }
                });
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

            // Calculate running balances using ALL transactions in the date range.
            var runningBalance = openingBalance;

            var allEntryViewModels = filteredEntries.Select(entry =>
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

            // Apply transaction type filter only after calculating running balances.
            var entryViewModels = entryType.HasValue
                ? allEntryViewModels
                    .Where(e => e.EntryType == entryType.Value)
                    .ToList()
                : allEntryViewModels;

            // Apply pagination after calculating running balances.
            var totalRecords = entryViewModels.Count;

            var totalPages = (int)Math.Ceiling(
                totalRecords / (double)pageSize);

            page = totalPages > 0
                ? Math.Min(page, totalPages)
                : 1;

            var paginatedEntries = entryViewModels
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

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
                EntryType = entryType,


                Entries = new PagedResult<LedgerEntryViewModel>
                {
                    Items = paginatedEntries,
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalRecords = totalRecords
                }
            };

            return View(model);
        }
        [HttpGet]
        public async Task<IActionResult> Create(int customerId)
        {
            var customer = await _customerService.GetCustomerByIdAsync(customerId);
            if(customer == null)
                return NotFound();

            var model = new LedgerEntryFormViewModel
            {
                CustomerId = customerId,
                EntryDate = IndiaTime.Now
            };
            ViewBag.CustomerName = customer.FullName;
            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LedgerEntryFormViewModel model)
        {
            var customer = await _customerService.GetCustomerByIdAsync(model.CustomerId);
            if (customer == null || !customer.IsActive)
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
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

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var entry = await _ledgerService.GetLedgerEntryByIdAsync(id);

            if (entry == null)
                return NotFound();

            var customer = await _customerService.GetCustomerByIdAsync(entry.CustomerId);

            if (customer == null)
                return NotFound();

            var model = new LedgerEntryFormViewModel
            {
                Id = entry.Id,
                CustomerId = entry.CustomerId,
                EntryType = entry.EntryType,
                Amount = entry.Amount,
                EntryDate = entry.EntryDate,
                Description = entry.Description
            };

            ViewBag.CustomerName = customer.FullName;

            return View("Create", model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(LedgerEntryFormViewModel model)
        {
            var existingEntry = await _ledgerService.GetLedgerEntryByIdAsync(model.Id);

            if (existingEntry == null)
                return NotFound();

            var customer = await _customerService.GetCustomerByIdAsync(existingEntry.CustomerId);

            if (customer == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.CustomerName = customer.FullName;
                model.CustomerId = existingEntry.CustomerId;

                return View("Create", model);
            }

            var updatedEntry = new LedgerEntry
            {
                Id = existingEntry.Id,
                CustomerId = existingEntry.CustomerId,
                EntryType = model.EntryType,
                Amount = model.Amount,
                EntryDate = model.EntryDate,
                Description = model.Description
            };

            await _ledgerService.UpdateLedgerEntryAsync(updatedEntry);

            TempData["Success"] = "Transaction updated successfully.";

            return RedirectToAction(nameof(Index), new
            {
                customerId = existingEntry.CustomerId
            });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var entry = await _ledgerService.GetLedgerEntryByIdAsync(id);

            if (entry == null)
                return NotFound();

            var customerId = entry.CustomerId;

            await _ledgerService.DeleteLedgerEntryAsync(id);

            TempData["Success"] = "Transaction deleted successfully.";

            return RedirectToAction(nameof(Index), new
            {
                customerId
            });
        }

        [HttpGet]
        public async Task<IActionResult> ExportToExcel(int customerId, DateTime? startDate, DateTime? endDate, LedgerEntryType? entryType)
        {
            if (entryType.HasValue && !Enum.IsDefined(typeof(LedgerEntryType), entryType.Value))
            {
                return BadRequest();
            }
            var customer = await _customerService.GetCustomerByIdAsync(customerId);

            if (customer == null)
                return NotFound();

            if (startDate.HasValue && endDate.HasValue &&
                startDate.Value.Date > endDate.Value.Date)
            {
                return RedirectToAction(nameof(Index), new
                {
                    customerId,
                    startDate,
                    endDate,
                    entryType
                });
            }

            var entries = await _ledgerService.GetCustomerLedgerAsync(customerId);

            var orderedEntries = entries
                .OrderBy(e => e.EntryDate)
                .ThenBy(e => e.Id)
                .ToList();

            // Calculate opening balance.
            var openingBalance = startDate.HasValue
                ? orderedEntries
                    .Where(e => e.EntryDate.Date < startDate.Value.Date)
                    .Sum(e => e.EntryType == LedgerEntryType.Borrow
                        ? e.Amount
                        : -e.Amount)
                : 0m;

            // Apply date filters.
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

            // Calculate running balances using all transactions.
            var runningBalance = openingBalance;

            var allEntries = filteredEntries.Select(entry =>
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

            // Apply transaction type filter.
            var exportEntries = entryType.HasValue
                ? allEntries.Where(e => e.EntryType == entryType.Value).ToList()
                : allEntries;

            using var workbook = new XLWorkbook();

            var worksheet = workbook.Worksheets.Add("Customer Ledger");

            // Title
            worksheet.Cell("A1").Value = "CUSTOMER LEDGER";
            worksheet.Range("A1:F1").Merge();

            worksheet.Cell("A2").Value = "Customer Name";
            worksheet.Cell("B2").Value = customer.FullName;

            worksheet.Cell("A3").Value = "Mobile Number";
            worksheet.Cell("B3").Value = customer.MobileNumber;

            worksheet.Cell("A4").Value = "Current Balance";
            worksheet.Cell("B4").Value = orderedEntries.Sum(e =>
                e.EntryType == LedgerEntryType.Borrow
                    ? e.Amount
                    : -e.Amount);

            worksheet.Cell("A6").Value = "Date";
            worksheet.Cell("B6").Value = "Transaction Type";
            worksheet.Cell("C6").Value = "Borrow";
            worksheet.Cell("D6").Value = "Payment";
            worksheet.Cell("E6").Value = "Description";
            worksheet.Cell("F6").Value = "Running Balance";

            var row = 7;

            foreach (var entry in exportEntries)
            {
                worksheet.Cell(row, 1).Value = entry.EntryDate;
                worksheet.Cell(row, 2).Value = entry.EntryType.ToString();

                if (entry.EntryType == LedgerEntryType.Borrow)
                    worksheet.Cell(row, 3).Value = entry.Amount;
                else
                    worksheet.Cell(row, 4).Value = entry.Amount;

                worksheet.Cell(row, 5).Value = entry.Description;
                worksheet.Cell(row, 6).Value = entry.RunningBalance;

                row++;
            }

            // Format worksheet.
            worksheet.Range("A1:F1").Style.Font.Bold = true;
            worksheet.Range("A6:F6").Style.Font.Bold = true;
            worksheet.Range("A6:F6").Style.Fill.BackgroundColor =
                XLColor.LightGray;

            worksheet.Column(1).Style.DateFormat.Format = "dd-MM-yyyy HH:mm";
            worksheet.Column(3).Style.NumberFormat.Format = "#,##0.00";
            worksheet.Column(4).Style.NumberFormat.Format = "#,##0.00";
            worksheet.Column(6).Style.NumberFormat.Format = "#,##0.00";

            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();

            workbook.SaveAs(stream);

            var safeCustomerName = string.Join("_",
                customer.FullName.Split(Path.GetInvalidFileNameChars()));

            var fileName = $"CustomerLedger_{safeCustomerName}_{IndiaTime.Now:dd-MM-yyyy_HH-mm-ss}.xlsx";
            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

    }
}
