using Api.Models;

namespace Api.DAL
{
    public interface IPurchaseOrderRepository
    {
        Task<int> CreateAsync(PurchaseOrder purchaseOrder);
        Task<IEnumerable<PurchaseOrder>> GetPendingPosAsync();
    }
}