using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.DAL
{
    public class PurchaseOrderRepository : IPurchaseOrderRepository
    {
        private readonly VesselDbContext _db;
        private readonly ILogger<PurchaseOrderRepository> _logger;

        public PurchaseOrderRepository(VesselDbContext db, ILogger<PurchaseOrderRepository> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<int> CreateAsync(PurchaseOrder purchaseOrder)
        {
            try
            {
                await _db.PurchaseOrders.AddAsync(purchaseOrder);
                await _db.SaveChangesAsync();
                return purchaseOrder.Id;
            }
            catch (Exception e)
            {
                _logger.LogError("[PurchaseOrderRepo] Create failed: {Error}", e.Message);
                return -1;
            }
        }

        public async Task<IEnumerable<PurchaseOrder>> GetPendingPosAsync()
        {
            try
            {
                return await _db.PurchaseOrders
                    .Include(p => p.Vessel)
                    .Include(p => p.Supplier)
                    .Where(p => p.RequiresReview)
                    .ToListAsync();
            }
            catch (Exception e)
            {
                _logger.LogError("[PurchaseOrderRepo] GetPendingPosAsync failed: {Error}", e.Message);
                return new List<PurchaseOrder>();
            }
        }
    }
}