using ClosedXML.Excel;
using HansdeepKhataLedger.Application.Common;
using HansdeepKhataLedger.Application.Interfaces.Services;
using HansdeepKhataLedger.Domain.Entities.Common.Reports;
using HansdeepKhataLedger.Web.Models.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HansdeepKhataLedger.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ILedgerService _ledgerService;

        public ReportsController(ILedgerService ledgerService)
        {
            _ledgerService = ledgerService;
        }
        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm, DateTime? startDate,DateTime? endDate,int page = 1,int pageSize = 10)
        {
            page = Math.Max(1, page);
            pageSize = pageSize is 10 or 25 or 50 ? pageSize : 10;

            if (startDate.HasValue && endDate.HasValue &&
                startDate.Value.Date > endDate.Value.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Start date cannot be later than end date.");

                return View(new ReportsIndexViewModel
                {
                    SearchTerm = searchTerm,
                    StartDate = startDate,
                    EndDate = endDate,
                    CustomerOutstandingReports = new PagedResult<CustomerOutstandingReport>
                    {
                        CurrentPage = page,
                        PageSize = pageSize
                    }
                });
            }

            var customers = await _ledgerService.GetCustomerOutstandingReportsAsync(
                searchTerm, startDate, endDate);

            var totalRecords = customers.Count;

            var totalPages = (int)Math.Ceiling(
                totalRecords / (double)pageSize);

            page = totalPages > 0
                ? Math.Min(page, totalPages)
                : 1;

            var paginatedCustomers = customers
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var model = new ReportsIndexViewModel
            {
                SearchTerm = searchTerm,

                TotalCustomers = totalRecords,

                CustomersWithDues = customers.Count(c =>
                    c.OutstandingAmount > 0),

                TotalCredit = await _ledgerService.GetTotalCreditAmountAsync(
                    searchTerm, startDate, endDate),

                TotalCollection = await _ledgerService.GetTotalPaymentAmountAsync(
                    searchTerm, startDate, endDate),

                StartDate = startDate,
                EndDate = endDate,

                TotalOutstanding = customers
                    .Where(c => c.OutstandingAmount > 0)
                    .Sum(c => c.OutstandingAmount),

                CustomerOutstandingReports = new PagedResult<CustomerOutstandingReport>
                {
                    Items = paginatedCustomers,
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalRecords = totalRecords
                }
            };

            return View(model);
        }
        [HttpGet]
        public async Task<IActionResult> ExportExcel(string? searchTerm,DateTime? startDate,DateTime? endDate)
        {
            if (startDate.HasValue && endDate.HasValue &&
                startDate.Value.Date > endDate.Value.Date)
            {
                return BadRequest("Start date cannot be later than end date.");
            }

            var customers = await _ledgerService.GetCustomerOutstandingReportsAsync(searchTerm, startDate, endDate);

            using var workbook = new XLWorkbook();

            var worksheet = workbook.Worksheets.Add("Customer Outstanding");

            // Headers
                    string[] headers =
                    {
                "Customer",
                "Village",
                "Area",
                "Mobile",
                "Credit",
                "Collection",
                "Outstanding",
                "Balance Status",
                "Last Transaction"
            };

            for (int col = 0; col < headers.Length; col++)
            {
                worksheet.Cell(1, col + 1).Value = headers[col];
            }

            var headerRange = worksheet.Range(1, 1, 1, headers.Length);

            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#2563EB");
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Customer data
            int row = 2;

            foreach (var customer in customers)
            {
                string balanceStatus =
                    customer.OutstandingAmount > 0 ? "Due" :
                    customer.OutstandingAmount < 0 ? "Advance" :
                    "Settled";

                worksheet.Cell(row, 1).Value = customer.CustomerName;
                worksheet.Cell(row, 2).Value = customer.VillageName;
                worksheet.Cell(row, 3).Value = customer.AreaName ?? "";
                worksheet.Cell(row, 4).Value = customer.MobileNumber ?? "";
                worksheet.Cell(row, 5).Value = customer.TotalCredit;
                worksheet.Cell(row, 6).Value = customer.TotalPayment;
                worksheet.Cell(row, 7).Value = Math.Abs(customer.OutstandingAmount);
                worksheet.Cell(row, 8).Value = balanceStatus;

                if (customer.LastTransactionDate.HasValue)
                {
                    worksheet.Cell(row, 9).Value =
                        customer.LastTransactionDate.Value;
                }

                row++;
            }

            // Formatting
            worksheet.Columns(5, 7).Style.NumberFormat.Format = "₹#,##0.00";
            worksheet.Column(9).Style.DateFormat.Format = "dd MMM yyyy";

            worksheet.RangeUsed()?.SetAutoFilter();

            worksheet.SheetView.FreezeRows(1);

            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();

            workbook.SaveAs(stream);
            var fileName = $"Customer-Outstanding-Report-{IndiaTime.Now:dd-MM-yyyy_HH-mm-ss}.xlsx";
            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

    }
}
