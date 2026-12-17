using DocumentFormat.OpenXml.Wordprocessing;
using HansdeepKhataLedger.Application.Common;
using HansdeepKhataLedger.Application.Interfaces.Repositories;
using HansdeepKhataLedger.Application.Interfaces.Services;
using HansdeepKhataLedger.Domain.Entities;
using HansdeepKhataLedger.Web.Models.Customer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace HansdeepKhataLedger.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CustomerController : BaseController
    {
        private readonly ICustomerService _customerService;
        private readonly ILogger<CustomerController> _logger;

        public CustomerController(ICustomerService customerService, ILogger<CustomerController> logger)
        {
            _customerService = customerService;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string? searchTerm, int? villageId, int? areaId, int page = 1)
        {
            var result = await _customerService.GetAllCustomersAsync(searchTerm, villageId, areaId, page, ApplicationConstants.DefaultPageSize);
            var customerIds = result.Items.Select(c => c.Id).ToList();

            var ledgerSummaries = await _customerService
                .GetCustomerLedgerSummariesAsync(customerIds);

            var ledgerSummaryLookup = ledgerSummaries
                .ToDictionary(x => x.CustomerId);
            var model = new CustomerIndexViewModel
            {
                SearchTerm = searchTerm,
                VillageId = villageId,
                AreaId = areaId,
                Customers = new PagedResult<CustomerListItemViewModel>
                {
                    Items = result.Items.Select(customer => new CustomerListItemViewModel
                    {
                        Id = customer.Id,
                        FullName = customer.FullName,
                        MobileNumber = customer.MobileNumber ?? string.Empty,
                        VillageName = customer.Village?.Name ?? string.Empty,
                        AreaName = customer.Area?.Name,
                        IsActive = customer.IsActive,
                        PendingBalance = ledgerSummaryLookup.TryGetValue(customer.Id, out var summary)
                            ? summary.PendingBalance
                            : 0,
                        LastTransactionDate = ledgerSummaryLookup.TryGetValue(customer.Id, out summary)
                            ? summary.LastTransactionDate
                            : null
                    }).ToList(),
                    CurrentPage = result.CurrentPage,
                    PageSize = result.PageSize,
                    TotalRecords = result.TotalRecords
                }
            };
           await LoadDropdownsAsync(villageId, areaId);
           return View(model);
        }
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadDropdownsAsync();
            return View(new CustomerFormViewModel());
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CustomerFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(model.VillageId);
                return View(model);
            }
            if (await _customerService.MobileNumberExistsAsync(model.MobileNumber.Trim()))
            {
                ModelState.AddModelError(nameof(model.MobileNumber),
                    "A customer with this mobile number already exists.");

                await LoadDropdownsAsync(model.VillageId);
                return View(model);
            }
            var customer = new Customer
            {
                FullName = model.FullName,
                MobileNumber = model.MobileNumber.Trim(),
                AlternateMobileNumber = model.AlternateMobileNumber?.Trim(),
                VillageId = model.VillageId,
                AreaId = model.AreaId,
                Notes = model.Notes,
                IsActive = true
            };
            try
            {
                await _customerService.AddCustomerAsync(customer, CurrentUserId);
            }
            catch (DuplicateMobileNumberException)
            {
                ModelState.AddModelError(
                    nameof(model.MobileNumber),
                    "A customer with this mobile number already exists.");

                await LoadDropdownsAsync(model.VillageId, model.AreaId);
                return View(model);
            }

            TempData["Success"] = "Customer added successfully.";

            return RedirectToAction(nameof(Index));

        }
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var customer = await _customerService.GetCustomerByIdAsync(id);
            if (customer == null)
                return NotFound();


            await LoadDropdownsAsync(customer.VillageId, customer.AreaId);
            var model = new CustomerFormViewModel
            {
                Id = customer.Id,
                FullName = customer.FullName,
                MobileNumber = customer.MobileNumber,
                AlternateMobileNumber = customer.AlternateMobileNumber,
                VillageId = customer.VillageId,
                AreaId = customer.AreaId,
                Notes = customer.Notes,
            };

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CustomerFormViewModel model)
        {
            var existingCustomer = await _customerService.GetCustomerByIdAsync(model.Id);

            if (existingCustomer == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                await LoadDropdownsAsync(model.VillageId, model.AreaId);
                return View(model);
            }
            if (await _customerService.MobileNumberExistsAsync(model.MobileNumber.Trim(),model.Id))
            {
                ModelState.AddModelError(nameof(model.MobileNumber),
                    "A customer with this mobile number already exists.");

                await LoadDropdownsAsync(model.VillageId);
                return View(model);
            }
            var customer = new Customer
            {
                Id = model.Id,
                FullName = model.FullName,
                MobileNumber = model.MobileNumber.Trim(),
                AlternateMobileNumber = model.AlternateMobileNumber?.Trim(),
                VillageId = model.VillageId,
                AreaId = model.AreaId,
                Notes = model.Notes,
                IsActive = existingCustomer.IsActive
            };
            try
            {
                await _customerService.UpdateCustomerAsync(customer, CurrentUserId);
            }
            catch (DuplicateMobileNumberException)
            {
                ModelState.AddModelError(
                    nameof(model.MobileNumber),
                    "A customer with this mobile number already exists.");

                await LoadDropdownsAsync(model.VillageId, model.AreaId);
                return View(model);
            }
            TempData["Success"] = "Customer updated successfully";
            return RedirectToAction(nameof(Index));
        }
        

        [HttpGet]
        public async Task<IActionResult> GetAreas(int villageId)
        {
            var areas = await _customerService.GetAreasByVillageAsync(villageId);
            return Json(areas.Select(a => new
            {
                id = a.Id,
                text = a.Name
            }));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVillage(string name)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Village name is required"
                    });
                }

                var village = await _customerService.AddVillageAsync(name);
                return Json(new
                {
                    success = true,
                    id = village.Id,
                    text = village.Name
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while creating village.");
                return BadRequest(new
                {
                    success = false,
                    message = "Unable to create village. Please try again."
                });
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateArea(string name, int villageId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Area name is required"
                    });
                }


                var area = await _customerService.AddAreaAsync(name, villageId);
                return Json(new
                {
                    success = true,
                    id = area.Id,
                    text = area.Name
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while creating area.");
                return BadRequest(new
                {
                    success = false,
                    message = "Unable to create area. Please try again."
                });
            }
        }
        private async Task LoadDropdownsAsync(int? villageId = null, int? areaId = null)
        {
            ViewBag.Villages = new SelectList(
                await _customerService.GetVillagesAsync(),
                "Id",
                "Name",
                villageId);


            var Areas = villageId.HasValue
                ? await _customerService.GetAreasByVillageAsync(villageId.Value)
                : new List<Area>();

            ViewBag.Areas = new SelectList(
                Areas,
                "Id",
                "Name",
                areaId);

        }
    }
}
