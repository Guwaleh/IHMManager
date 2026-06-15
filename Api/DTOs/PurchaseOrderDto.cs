namespace Api.DTOs
{
    public class PurchaseOrderDto
    {
        public string PoNumber { get; set; } = string.Empty;
        public string ImoNo { get; set; } = string.Empty;
        public string VesselId { get; set; } = string.Empty;
        public string SupplierName { get; set; } = string.Empty;
        public List<PoItemDto> Items { get; set; } = new List<PoItemDto>();
    }

    public class PoItemDto
    {
        public string Description { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }
}