using System.Threading.Tasks;

namespace managementSystem.Services
{
    public interface ISalesService
    {
        Task ProcessSaleAsync(int productId, int quantity, string cashierId);

        Task ProcessSaleAsync(SaleRequest request, string cashierId);
    }
}
