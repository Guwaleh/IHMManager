namespace Api.Contracts.Events
{
    // Message contract published to the MassTransit queue when an external
    // system submits a purchase order
    public class PurchaseOrderReceived
    {
        public string PoNumber { get; set; } = string.Empty;
        public string ImoNo { get; set; } = string.Empty; // Used to resolve the vessel
        public string SupplierName { get; set; } = string.Empty;
        public List<PoItemMessage> Items { get; set; } = new List<PoItemMessage>();
    }

    public class PoItemMessage
    {
        public string Description { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }
}