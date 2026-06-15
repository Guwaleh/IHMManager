namespace Api.Services;

// 1-based column indices for the IHM export/import Excel template.
// Rows 1-3 are headers; data starts at row 4.
// Columns P-S (16-19) are hidden from the user but preserved for round-trip import.
// If you add or shift a column, update both ExportComponentsToExcel and ImportComponentsFromExcelAsync.
public static class ExcelColumnIndices
{
    // Visible columns (A–O)
    public const int ToBeListedIn        = 1;
    public const int SamplingOrVisualCheck = 2;
    public const int EquipmentName       = 3;
    public const int Location            = 4;
    public const int HazardousMaterial   = 5;
    public const int ValueMass           = 6;
    public const int ValueMassUnit       = 7;
    public const int Quantity            = 8;
    public const int QuantityUnit        = 9;
    public const int ApproxQuantityTotal = 10;
    public const int ApproxQuantityUnit  = 11;
    public const int PartsWhereUsed      = 12;
    public const int Remarks             = 13;
    public const int CompanyName         = 14;
    public const int InstallationDate    = 15;

    // Hidden columns (P–S) — carry internal metadata for round-trip support
    public const int SDoC_Supplier       = 16;
    public const int Manufacturer        = 17;
    public const int HazmatDeclaredInMD  = 18;
    public const int SystemId            = 19;

    public const int TotalColumns       = 19;
    public const int FirstVisibleColumn = ToBeListedIn;
    public const int LastVisibleColumn  = InstallationDate;
    public const int FirstHiddenColumn  = SDoC_Supplier;
    public const int LastHiddenColumn   = SystemId;

    // Converts a 1-based index to a column letter, e.g. 1 → "A", 13 → "M"
    public static string GetColumnLetter(int index)
    {
        if (index < 1 || index > 702)
            throw new ArgumentOutOfRangeException(nameof(index));

        string result = "";
        while (index > 0)
        {
            index--;
            result = (char)('A' + index % 26) + result;
            index /= 26;
        }
        return result;
    }

    public static string GetColumnName(int index) => index switch
    {
        ToBeListedIn => $"{GetColumnLetter(ToBeListedIn)}: To Be Listed In",
        SamplingOrVisualCheck => $"{GetColumnLetter(SamplingOrVisualCheck)}: Sampling/Visual Check",
        EquipmentName => $"{GetColumnLetter(EquipmentName)}: Equipment Name",
        Location => $"{GetColumnLetter(Location)}: Location",
        HazardousMaterial => $"{GetColumnLetter(HazardousMaterial)}: Hazardous Material",
        ValueMass => $"{GetColumnLetter(ValueMass)}: Value/Mass",
        ValueMassUnit => $"{GetColumnLetter(ValueMassUnit)}: Unit",
        Quantity => $"{GetColumnLetter(Quantity)}: Quantity",
        QuantityUnit => $"{GetColumnLetter(QuantityUnit)}: Unit",
        ApproxQuantityTotal => $"{GetColumnLetter(ApproxQuantityTotal)}: Approx Quantity Total",
        ApproxQuantityUnit => $"{GetColumnLetter(ApproxQuantityUnit)}: Unit",
        PartsWhereUsed => $"{GetColumnLetter(PartsWhereUsed)}: Parts Where Used",
        Remarks => $"{GetColumnLetter(Remarks)}: Remarks",
        CompanyName => $"{GetColumnLetter(CompanyName)}: Company Name",
        InstallationDate => $"{GetColumnLetter(InstallationDate)}: Installation Date",
        SDoC_Supplier => $"{GetColumnLetter(SDoC_Supplier)}: [HIDDEN] SDoC Supplier",
        Manufacturer => $"{GetColumnLetter(Manufacturer)}: [HIDDEN] Manufacturer",
        HazmatDeclaredInMD => $"{GetColumnLetter(HazmatDeclaredInMD)}: [HIDDEN] Hazmat in MD",
        SystemId => $"{GetColumnLetter(SystemId)}: [HIDDEN] System ID",
        _ => "Unknown"
    };
}
