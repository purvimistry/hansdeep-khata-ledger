using HansdeepKhataLedger.Application.Common;

namespace HansdeepKhataLedger.Web.Models.Customer
{
    public class CustomerIndexViewModel
    {
        public PagedResult<CustomerListItemViewModel> Customers { get; set; } = new();
        public string? SearchTerm { get; set; }
        public int? VillageId { get; set; }
        public int? AreaId { get; set; }
        public bool? IsActive { get; set; }
        public string SortBy { get; set; } = "Name";
        public bool SortDescending { get; set; }
    }
}
