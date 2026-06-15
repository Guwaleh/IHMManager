namespace Api.DTOs
{
    public class DashboardDto
    {
        // Fleet overview
        public int TotalVessels { get; set; }
        public int TotalComponents { get; set; }
        public int TotalHazmatDeclarations { get; set; }

        // Compliance health
        public int VesselsWithIhm { get; set; }
        public int VesselsWithoutIhm { get; set; }
        public int ComponentsMissingSdoc { get; set; }
        public int ComponentsMissingMd { get; set; }
        public int ComponentsWithThresholdViolations { get; set; }

        // Top materials
        public List<MaterialFrequencyDto> TopMaterials { get; set; } = new();
    }

    public class MaterialFrequencyDto
    {
        public string MaterialName { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
