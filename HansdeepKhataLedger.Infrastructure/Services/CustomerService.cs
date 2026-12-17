using HansdeepKhataLedger.Application.Common;
using HansdeepKhataLedger.Application.Interfaces.Repositories;
using HansdeepKhataLedger.Application.Interfaces.Services;
using HansdeepKhataLedger.Domain.Entities;
using HansdeepKhataLedger.Infrastructure.Persistence;
using HansdeepKhataLedger.Infrastructure.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HansdeepKhataLedger.Infrastructure.Services
{
    public class CustomerService : ICustomerService
    {
        private readonly AppDbContext _dbContext;
        private readonly ICustomerRepository _customerRepository;
        private readonly IVillageRepository _villageRepository;
        private readonly IAreaRepository _areaRepository;
        private readonly ILedgerRepository _ledgerRepository;
        public CustomerService(AppDbContext dbContext, ICustomerRepository customerRepository, IVillageRepository villageRepository, IAreaRepository areaRepository, ILedgerRepository ledgerRepository)
        {
            _dbContext = dbContext;
            _customerRepository = customerRepository;
            _villageRepository = villageRepository;
            _areaRepository = areaRepository;
            _ledgerRepository = ledgerRepository;
        }

        public async Task AddCustomerAsync(Customer customer,  int userId)
        {
            if (customer == null)
                throw new ArgumentNullException(nameof(customer));

            if (string.IsNullOrWhiteSpace(customer.FullName))
                throw new ArgumentException("Customer name is required.");

            if (customer.FullName.Trim().Length > 100)
                throw new ArgumentException("Customer name cannot exceed 100 characters.");

            if (customer.MobileNumber?.Length > 15)
                throw new ArgumentException("Mobile number cannot exceed 15 characters.");

            if (customer.AlternateMobileNumber?.Length > 15)
                throw new ArgumentException("Alternate mobile number cannot exceed 15 characters.");

            if (customer.Notes?.Length > 100)
                throw new ArgumentException("Notes cannot exceed 100 characters.");

            if (!string.IsNullOrWhiteSpace(customer.MobileNumber))
            {
                var mobileExists = await _customerRepository
                    .MobileNumberExistsAsync(customer.MobileNumber);

                if (mobileExists)
                    throw new ArgumentException("Mobile number already exists.");
            }
            var village = await _villageRepository.GetByIdAsync(customer.VillageId);

            if (village == null)
                throw new ArgumentException("Selected village does not exist.");

            if (customer.AreaId.HasValue)
            {
                var area = await _areaRepository.GetByIdAsync(customer.AreaId.Value);

                if (area == null || area.VillageId != customer.VillageId)
                    throw new ArgumentException("Selected area does not belong to the selected village.");
            }

            customer.CreatedByUserId = userId;
            customer.CreatedAt = IndiaTime.Now;
             await _customerRepository.AddAsync(customer);
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateMobileNumberException(ex))
            {
                throw new DuplicateMobileNumberException();
            }
             
        }

        public async Task<PagedResult<Customer>> GetAllCustomersAsync(string? searchTerm, int? villageId, int? areaId, int page, int pageSize)
        {
            return await _customerRepository.GetAllAsync(searchTerm,villageId,areaId,page,pageSize);
        }
        public async Task<List<Customer>> GetActiveCustomersAsync()
        {
            return await _customerRepository.GetActiveCustomersAsync();
        }
        public async Task<Customer?> GetCustomerByIdAsync(int id)
        {
            return await _customerRepository.GetByIdAsync(id);
        }

        public async Task UpdateCustomerAsync(Customer customer,int userId)
        {
            var existingCustomer = await _customerRepository.GetByIdAsync(customer.Id);

            if (existingCustomer == null)
                throw new Exception("Customer not found");

            if (string.IsNullOrWhiteSpace(customer.FullName))
                throw new ArgumentException("Customer name is required.");

            if (customer.FullName.Trim().Length > 100)
                throw new ArgumentException("Customer name cannot exceed 100 characters.");

            if (customer.MobileNumber?.Length > 15)
                throw new ArgumentException("Mobile number cannot exceed 15 characters.");

            if (customer.AlternateMobileNumber?.Length > 15)
                throw new ArgumentException("Alternate mobile number cannot exceed 15 characters.");

            if (customer.Notes?.Length > 100)
                throw new ArgumentException("Notes cannot exceed 100 characters.");

            if (!string.IsNullOrWhiteSpace(customer.MobileNumber))
            {
                var mobileExists = await _customerRepository
                    .MobileNumberExistsAsync(customer.MobileNumber, customer.Id);

                if (mobileExists)
                    throw new ArgumentException("Mobile number already exists.");
            }

            var village = await _villageRepository.GetByIdAsync(customer.VillageId);

            if (village == null)
                throw new ArgumentException("Selected village does not exist.");

            if (customer.AreaId.HasValue)
            {
                var area = await _areaRepository.GetByIdAsync(customer.AreaId.Value);

                if (area == null || area.VillageId != customer.VillageId)
                    throw new ArgumentException("Selected area does not belong to the selected village.");
            }

            existingCustomer.FullName = customer.FullName;
            existingCustomer.MobileNumber = customer.MobileNumber;
            existingCustomer.AlternateMobileNumber = customer.AlternateMobileNumber;
            existingCustomer.VillageId = customer.VillageId;
            existingCustomer.AreaId = customer.AreaId;
            existingCustomer.Notes = customer.Notes;
            existingCustomer.IsActive = customer.IsActive;

            existingCustomer.UpdatedAt = IndiaTime.Now;
            existingCustomer.UpdatedByUserId = userId;
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicateMobileNumberException(ex))
            {
                throw new DuplicateMobileNumberException();
            }
        }

        public async Task<List<Village>> GetVillagesAsync()
        {
            return await _villageRepository.GetAllAsync();
        }
        public async Task<Village> AddVillageAsync(string name)
        {
            
            if (string.IsNullOrWhiteSpace(name.Trim()))
                throw new Exception("Village name is required");

            var existingVillage =await _villageRepository.GetByNameAsync(name);
            if (existingVillage != null)
                throw new Exception("Village already exists");

            var village = new Village
            {
                Name = name
            };
            await _villageRepository.AddAsync(village);
            await _dbContext.SaveChangesAsync();

            return village;
        }
        public async Task<Area> AddAreaAsync(string name, int villageId)
        {
            
            if (string.IsNullOrWhiteSpace(name.Trim()))
                throw new Exception("Area name is required");


            var village = await _villageRepository.GetByIdAsync(villageId);
            if (village == null)
                throw new Exception("Village not found");


            var existingArea = await _areaRepository.GetByNameAsync(name, villageId);
            if (existingArea != null)
                return existingArea;

            var area = new Area
            {
                VillageId = villageId,
                Name = name
            };
            await _areaRepository.AddAsync(area);
            await _dbContext.SaveChangesAsync();

            return area;
        }
        public async Task<List<Area>> GetAreasByVillageAsync(int villageId)
        {
            return await _areaRepository.GetByVillageIdAsync(villageId);
        }
        public async Task<bool> MobileNumberExistsAsync(string mobileNumber, int? excludeCustomerId = null)
        {
            return await _customerRepository.MobileNumberExistsAsync(mobileNumber, excludeCustomerId);
        }
        public async Task<List<CustomerLedgerSummary>> GetCustomerLedgerSummariesAsync(
    List<int> customerIds)
        {
            return await _ledgerRepository.GetCustomerLedgerSummariesAsync(customerIds);
        }
        private bool IsDuplicateMobileNumberException(DbUpdateException ex)
        {
            var sqlException = ex.InnerException as SqlException;

            return sqlException != null &&
                   (sqlException.Number == 2601 || sqlException.Number == 2627) &&
                   sqlException.Message.Contains(
                       "IX_Customers_MobileNumber",
                       StringComparison.OrdinalIgnoreCase);
        }
    }
}
