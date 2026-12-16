using HansdeepKhataLedger.Application.Common;
using HansdeepKhataLedger.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HansdeepKhataLedger.Application.Interfaces.Repositories
{
    public interface ICustomerRepository
    {
        Task<PagedResult<Customer>> GetAllAsync(string? searchTerm, int? villageId, int? areaId, int page, int pageSize);
        Task<List<Customer>> GetActiveCustomersAsync();
        Task<Customer?> GetByIdAsync(int id);
        Task AddAsync(Customer customer);
        void Update(Customer customer);
        Task<bool> ExistsAsync(int id);
        Task<bool> MobileNumberExistsAsync(string mobileNumber, int? excludeCustomerId = null);
        Task<int> GetTotalCustomersAsync();
    }
}
