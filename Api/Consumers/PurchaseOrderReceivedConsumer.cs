using MassTransit;
using Microsoft.EntityFrameworkCore;
using Api.Models;
using Api.DAL;
using Api.Contracts.Events;

namespace Api.Consumers
{
    // Consumes purchase orders published by external ERP systems (machine-to-machine
    // integration) and flags any order lines that may contain hazardous materials
    public class PurchaseOrderReceivedConsumer : IConsumer<PurchaseOrderReceived>
    {
        private readonly IPurchaseOrderRepository _poRepo;
        private readonly IVesselRepository _vesselRepo;
        private readonly VesselDbContext _dbContext;

        public PurchaseOrderReceivedConsumer(
            IPurchaseOrderRepository poRepo,
            IVesselRepository vesselRepo,
            VesselDbContext dbContext)
        {
            _poRepo = poRepo;
            _vesselRepo = vesselRepo;
            _dbContext = dbContext;
        }

        public async Task Consume(ConsumeContext<PurchaseOrderReceived> context)
        {
            var incomingPo = context.Message;

            var vessel = await _vesselRepo.GetVesselByImo(incomingPo.ImoNo);
            if (vessel == null) return;

            // Resolve the supplier by name, creating it if this is the first
            // order from them
            var supplier = await _dbContext.Suppliers.FirstOrDefaultAsync(s => s.Name == incomingPo.SupplierName);
            if (supplier == null)
            {
                supplier = new Supplier { Name = incomingPo.SupplierName };
                _dbContext.Suppliers.Add(supplier);
                await _dbContext.SaveChangesAsync();
            }

            // Flag the order for human review if any line matches a keyword
            // associated with hazardous materials
            string[] hazardousKeywords = { "asbestos", "gasket", "paint", "valve" };
            bool isFlagged = incomingPo.Items.Any(item =>
                hazardousKeywords.Any(keyword =>
                    item.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase)));

            var newPo = new PurchaseOrder
            {
                PoNumber = incomingPo.PoNumber,
                VesselId = vessel.Id,
                SupplierId = supplier.Id,
                RequiresReview = isFlagged,
                Status = isFlagged ? "Flagged" : "Pending",
                ItemsJson = System.Text.Json.JsonSerializer.Serialize(incomingPo.Items),
                CreatedAt = DateTime.UtcNow
            };

            await _poRepo.CreateAsync(newPo);
        }
    }
}
