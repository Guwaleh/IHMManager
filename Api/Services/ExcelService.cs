using ClosedXML.Excel;
using Api.Models;
using Api.DAL;
using Microsoft.EntityFrameworkCore;

namespace Api.Services;

// This service uses ExcelColumnIndices to maintain consistency between
// export and import operations. See ExcelColumnIndices.cs for column layout documentation.

public class ExcelService
{
    private readonly VesselDbContext _context;

    public ExcelService(VesselDbContext context)
    {
        _context = context;
    }

    public byte[] ExportComponentsToExcel(string imoNo)
    {
        var components = _context.Components
            .Include(c => c.Vessel)
                .ThenInclude(v => v!.Company)
            .Include(c => c.ComponentMaterials)
            .Include(c => c.ComponentLocations)
            .Where(c => c.Vessel!.ImoNo == imoNo && !c.IsDeleted)
            .ToList();

        using (var workbook = new XLWorkbook())
        {
            var worksheet = workbook.Worksheets.Add("IHM");

            // Top-level vessel metadata matching the template screenshot
            worksheet.Cell(1, 1).Value = "Vessel IMO No:";
            worksheet.Cell(1, 2).Value = imoNo;
            worksheet.Range(1, 1, 1, 2).Style.Font.Bold = true;

            // --- Hidden sheet for dropdown lists ---
            var listSheet = workbook.Worksheets.Add("Lists");
            listSheet.Visibility = XLWorksheetVisibility.VeryHidden;

            // Populate dropdown lists
            var ihmParts = new[] { "IHM Part I.1 Paints", "IHM Part I.2 Machinery & Equipment", "IHM Part I.3 Systems" };
            var yesNo = new[] { "Yes", "No" };
            var units = new[] { "mg/kg", "mg", "g", "kg", "tonnes", "%", "liter", "ml", "m²", "m³", "pcs" };
            var locationNames = new[]
            {
                "Accommodation space", "Cargo space", "Deck machinery",
                "Engine room (extended)", "Hull", "Navigation bridge",
                "Ship all over", "Technical space", "Vessel storage",
                "Weather deck (Navigation bridge top)"
            };

            for (int i = 0; i < ihmParts.Length; i++)
                listSheet.Cell(i + 1, 1).Value = ihmParts[i];       // Col A: IHM parts

            for (int i = 0; i < yesNo.Length; i++)
                listSheet.Cell(i + 1, 2).Value = yesNo[i];           // Col B: Yes/No

            for (int i = 0; i < units.Length; i++)
                listSheet.Cell(i + 1, 3).Value = units[i];           // Col C: Units (mass + quantity)

            // Col E: Hazardous materials (enum names — auto-updates with enum)
            var hazmatNames = Enum.GetNames<HazardousMaterial>();
            for (int i = 0; i < hazmatNames.Length; i++)
                listSheet.Cell(i + 1, 5).Value = hazmatNames[i];

            // Col F: Location names
            for (int i = 0; i < locationNames.Length; i++)
                listSheet.Cell(i + 1, 6).Value = locationNames[i];  // Col F: Locations

            // ---------------------------------------------------------
            // 1. BUILD HEADERS
            // ---------------------------------------------------------

            // Row 2 Headers (Merged/Top Level)
            worksheet.Range(2, ExcelColumnIndices.ValueMass, 2, ExcelColumnIndices.ValueMassUnit)
                .Merge().Value = "Value/Mass of hazmat in 1 Unit of the product";
            worksheet.Range(2, ExcelColumnIndices.Quantity, 2, ExcelColumnIndices.QuantityUnit)
                .Merge().Value = "x Quantity of product";
            worksheet.Range(2, ExcelColumnIndices.ApproxQuantityTotal, 2, ExcelColumnIndices.ApproxQuantityUnit)
                .Merge().Value = "Approximate Quantity";

            // Row 3 Headers (Main Columns)
            worksheet.Cell(3, ExcelColumnIndices.ToBeListedIn).Value = "To be listed in *";
            worksheet.Cell(3, ExcelColumnIndices.SamplingOrVisualCheck).Value = "Based on sampling/visual check? *";
            worksheet.Cell(3, ExcelColumnIndices.EquipmentName).Value = "Equipment Name *";
            worksheet.Cell(3, ExcelColumnIndices.Location).Value = "Location *";
            worksheet.Cell(3, ExcelColumnIndices.HazardousMaterial).Value = "Hazardous Material *";
            worksheet.Cell(3, ExcelColumnIndices.ValueMass).Value = "";
            worksheet.Cell(3, ExcelColumnIndices.ValueMassUnit).Value = "Unit";
            worksheet.Cell(3, ExcelColumnIndices.Quantity).Value = "";
            worksheet.Cell(3, ExcelColumnIndices.QuantityUnit).Value = "Unit";
            worksheet.Cell(3, ExcelColumnIndices.ApproxQuantityTotal).Value = "TOTAL";
            worksheet.Cell(3, ExcelColumnIndices.ApproxQuantityUnit).Value = "Unit";
            worksheet.Cell(3, ExcelColumnIndices.PartsWhereUsed).Value = "Parts where used *";
            worksheet.Cell(3, ExcelColumnIndices.Remarks).Value = "Remarks";
            worksheet.Cell(3, ExcelColumnIndices.CompanyName).Value = "Company Name";
            worksheet.Cell(3, ExcelColumnIndices.InstallationDate).Value = "Installation Date";

            // Hidden internal fields for round-trip import support
            worksheet.Cell(3, ExcelColumnIndices.SDoC_Supplier).Value = "SDoC Supplier";
            worksheet.Cell(3, ExcelColumnIndices.Manufacturer).Value = "Manufacturer";
            worksheet.Cell(3, ExcelColumnIndices.HazmatDeclaredInMD).Value = "Hazmat Declared in MD";
            worksheet.Cell(3, ExcelColumnIndices.SystemId).Value = "SYS_ID";

            // ---------------------------------------------------------
            // 2. STYLING
            // ---------------------------------------------------------
            var headerRange = worksheet.Range(2, 1, 3, ExcelColumnIndices.TotalColumns);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontName = "Arial";
            headerRange.Style.Font.FontSize = 10;
            headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            headerRange.Style.Alignment.WrapText = true;

            // Top-level grouping bars only
            worksheet.Range(2, ExcelColumnIndices.ValueMass, 2, ExcelColumnIndices.ApproxQuantityUnit)
                .Style.Fill.BackgroundColor = XLColor.LightGray;

            // All row 3 header cells should be gray to emphasize the column headers
            worksheet.Range(3, ExcelColumnIndices.FirstVisibleColumn, 3, ExcelColumnIndices.LastVisibleColumn)
                .Style.Fill.BackgroundColor = XLColor.LightGray;
            worksheet.Range(3, ExcelColumnIndices.FirstHiddenColumn, 3, ExcelColumnIndices.LastHiddenColumn)
                .Style.Fill.BackgroundColor = XLColor.White;

            // All other row 2 cells should stay white except the grouped blocks
            worksheet.Range(2, ExcelColumnIndices.FirstVisibleColumn, 2, ExcelColumnIndices.PartsWhereUsed)
                .Style.Fill.BackgroundColor = XLColor.White;
            worksheet.Range(2, ExcelColumnIndices.Remarks, 2, ExcelColumnIndices.LastHiddenColumn)
                .Style.Fill.BackgroundColor = XLColor.White;

            // Ensure header text is readable
            worksheet.Range(2, 1, 3, ExcelColumnIndices.TotalColumns).Style.Font.FontColor = XLColor.Black;

            // Explicit widths to match the desired IHM template layout.
            worksheet.Column(ExcelColumnIndices.ToBeListedIn).Width = 30.5;  // To be listed in
            worksheet.Column(ExcelColumnIndices.SamplingOrVisualCheck).Width = 30.5;  // Sampling/visual check
            worksheet.Column(ExcelColumnIndices.EquipmentName).Width = 35;    // Equipment Name
            worksheet.Column(ExcelColumnIndices.Location).Width = 45;    // Location
            worksheet.Column(ExcelColumnIndices.HazardousMaterial).Width = 55;    // Hazardous Material
            worksheet.Column(ExcelColumnIndices.ValueMass).Width = 7;     // Value/Mass
            worksheet.Column(ExcelColumnIndices.ValueMassUnit).Width = 4;     // Unit
            worksheet.Column(ExcelColumnIndices.Quantity).Width = 5;     // Quantity
            worksheet.Column(ExcelColumnIndices.QuantityUnit).Width = 5;     // Unit
            worksheet.Column(ExcelColumnIndices.ApproxQuantityTotal).Width = 7;  // TOTAL
            worksheet.Column(ExcelColumnIndices.ApproxQuantityUnit).Width = 5;     // Unit
            worksheet.Column(ExcelColumnIndices.PartsWhereUsed).Width = 19;   // Parts where used
            worksheet.Column(ExcelColumnIndices.Remarks).Width = 50;   // Remarks
            worksheet.Column(ExcelColumnIndices.CompanyName).Width = 28;   // Company Name
            worksheet.Column(ExcelColumnIndices.InstallationDate).Width = 15;   // Installation Date

            // Tall group row (2) for the merged headers, compact column header row (3)
            worksheet.Row(2).Height = 51;
            worksheet.Row(3).Height = 14;

            // ---------------------------------------------------------
            // 3. FILL DATA
            // ---------------------------------------------------------
            int row = 4;

            foreach (var comp in components)
            {
                var materials = comp.ComponentMaterials.Any() ? comp.ComponentMaterials.ToList() : new List<ComponentMaterial> { new ComponentMaterial() };
                var locations = comp.ComponentLocations.Any() ? comp.ComponentLocations.ToList() : new List<ComponentLocation> { new ComponentLocation() };

                foreach (var loc in locations)
                {
                    foreach (var mat in materials)
                    {
                        // A-L (Standard IHM Fields)
                        worksheet.Cell(row, ExcelColumnIndices.ToBeListedIn).Value = comp.ToBeListedIn;
                        worksheet.Cell(row, ExcelColumnIndices.SamplingOrVisualCheck).Value = comp.VisualCheck ? "Yes" : "No";
                        worksheet.Cell(row, ExcelColumnIndices.EquipmentName).Value = comp.EquipmentName;
                        worksheet.Cell(row, ExcelColumnIndices.Location).Value = loc.LocationName;
                        worksheet.Cell(row, ExcelColumnIndices.HazardousMaterial).Value = mat.MaterialName?.ToString() ?? string.Empty;
                        worksheet.Cell(row, ExcelColumnIndices.ValueMass).Value = mat.Mass;
                        worksheet.Cell(row, ExcelColumnIndices.ValueMassUnit).Value = mat.Unit.ToDisplayLabel();
                        worksheet.Cell(row, ExcelColumnIndices.Quantity).Value = loc.Quantity;
                        worksheet.Cell(row, ExcelColumnIndices.QuantityUnit).Value = loc.Unit.ToDisplayLabel();
                        worksheet.Cell(row, ExcelColumnIndices.ApproxQuantityTotal).FormulaA1 =
                            $"{ExcelColumnIndices.GetColumnLetter(ExcelColumnIndices.ValueMass)}{row}*{ExcelColumnIndices.GetColumnLetter(ExcelColumnIndices.Quantity)}{row}";
                        worksheet.Cell(row, ExcelColumnIndices.ApproxQuantityUnit).Value = mat.Unit.ToDisplayLabel();
                        worksheet.Cell(row, ExcelColumnIndices.PartsWhereUsed).Value = mat.PartsWhereUsed;

                        // M: Remarks — prefer location remarks, otherwise material remarks.
                        worksheet.Cell(row, ExcelColumnIndices.Remarks).Value = !string.IsNullOrWhiteSpace(loc.Remarks)
                            ? loc.Remarks
                            : mat.Remarks;

                        // N: Company Name (operator / vessel company)
                        worksheet.Cell(row, ExcelColumnIndices.CompanyName).Value = comp.Vessel?.Company?.Name ?? string.Empty;

                        // O: Installation Date — stored as a real Date value so Excel
                        // treats it as a date type (enables native calendar picker).
                        if (comp.InstallationDate.HasValue)
                            worksheet.Cell(row, ExcelColumnIndices.InstallationDate).Value = comp.InstallationDate.Value.Date;

                        // Hidden metadata fields preserved for import
                        worksheet.Cell(row, ExcelColumnIndices.SDoC_Supplier).Value = comp.SDoCSupplierName;
                        worksheet.Cell(row, ExcelColumnIndices.Manufacturer).Value = comp.ManufacturerName;
                        worksheet.Cell(row, ExcelColumnIndices.HazmatDeclaredInMD).Value = comp.HazmatDeclaredInMD ? "Yes" : "No";
                        worksheet.Cell(row, ExcelColumnIndices.SystemId).Value = comp.Id;

                        row++;
                    }
                }
            }

            // ---------------------------------------------------------
            // 4. DATA VALIDATION (Dropdowns)
            // ---------------------------------------------------------
            var dataRangeRows = 1000;

            // Col A: IHM Part dropdown
            worksheet.Range(4, ExcelColumnIndices.ToBeListedIn, dataRangeRows + 3, ExcelColumnIndices.ToBeListedIn)
                .CreateDataValidation().List(listSheet.Range("A1:A3"), true);

            // Col B: Yes/No dropdown (sampling/visual check)
            worksheet.Range(4, ExcelColumnIndices.SamplingOrVisualCheck, dataRangeRows + 3, ExcelColumnIndices.SamplingOrVisualCheck)
                .CreateDataValidation().List(listSheet.Range("B1:B2"), true);

            // Col D: Location name dropdown — suggestions only, custom text always allowed
            var locValidation = worksheet.Range(4, ExcelColumnIndices.Location, dataRangeRows + 3, ExcelColumnIndices.Location)
                .CreateDataValidation();
            locValidation.List(listSheet.Range(1, 6, locationNames.Length, 6), true);
            locValidation.ErrorStyle = XLErrorStyle.Information;  // never block — location is a free string

            // Col E: Hazardous material dropdown
            var hazmatCount = Enum.GetNames<HazardousMaterial>().Length;
            worksheet.Range(4, ExcelColumnIndices.HazardousMaterial, dataRangeRows + 3, ExcelColumnIndices.HazardousMaterial)
                .CreateDataValidation().List(listSheet.Range(1, 5, hazmatCount, 5), true);

            // Col F & H: Numeric (mass & quantity must be >= 0)
            worksheet.Range(4, ExcelColumnIndices.ValueMass, dataRangeRows + 3, ExcelColumnIndices.ValueMass)
                .CreateDataValidation().Decimal.EqualOrGreaterThan(0);
            worksheet.Range(4, ExcelColumnIndices.Quantity, dataRangeRows + 3, ExcelColumnIndices.Quantity)
                .CreateDataValidation().Decimal.EqualOrGreaterThan(0);

            // Col G: Mass unit dropdown
            worksheet.Range(4, ExcelColumnIndices.ValueMassUnit, dataRangeRows + 3, ExcelColumnIndices.ValueMassUnit)
                .CreateDataValidation().List(listSheet.Range(1, 3, units.Length, 3), true);

            // Col I & K: Quantity unit dropdown
            worksheet.Range(4, ExcelColumnIndices.QuantityUnit, dataRangeRows + 3, ExcelColumnIndices.QuantityUnit)
                .CreateDataValidation().List(listSheet.Range(1, 3, units.Length, 3), true);
            worksheet.Range(4, ExcelColumnIndices.ApproxQuantityUnit, dataRangeRows + 3, ExcelColumnIndices.ApproxQuantityUnit)
                .CreateDataValidation().List(listSheet.Range(1, 3, units.Length, 3), true);

            // Col O: Installation Date
            // 1. Format the entire data range as Date — this activates Excel's native
            //    calendar picker when a user clicks any cell in the column, including
            //    blank rows where they are adding a new component.
            worksheet.Range(4, ExcelColumnIndices.InstallationDate, dataRangeRows + 3, ExcelColumnIndices.InstallationDate)
                .Style.DateFormat.Format = "yyyy-MM-dd";

            // 2. Input message: shown as a tooltip when the user selects the cell.
            var dateValidation = worksheet.Range(4, ExcelColumnIndices.InstallationDate, dataRangeRows + 3, ExcelColumnIndices.InstallationDate)
                .CreateDataValidation();
            dateValidation.ShowInputMessage = true;
            dateValidation.InputTitle = "Installation Date";
            dateValidation.InputMessage = "Enter a date in YYYY-MM-DD format.\nExample: 2024-03-15\nLeave blank if not yet installed.";

            // 3. Warning-level error alert: shows a yellow triangle if the entry does
            //    not look like a date, but does NOT block the user from saving the file.
            //    Warning style is preferred over Stop here — a strict Stop would prevent
            //    the user from leaving the cell blank for "not yet installed" entries.
            dateValidation.ShowErrorMessage = true;
            dateValidation.ErrorStyle = XLErrorStyle.Warning;
            dateValidation.ErrorTitle = "Unexpected format";
            dateValidation.ErrorMessage = "The value entered does not look like a date.\nPreferred format: YYYY-MM-DD (e.g. 2024-03-15).\nOther accepted formats: DD/MM/YYYY, MM/DD/YYYY.";

            // Hide internal metadata columns (hidden to the user) and keep explicit widths
            worksheet.Columns(ExcelColumnIndices.FirstHiddenColumn, ExcelColumnIndices.LastHiddenColumn).Hide();

            // Add a thin border around all visible cells in the template.
            var usedRange = worksheet.Range(2, 1, row - 1, ExcelColumnIndices.TotalColumns);
            usedRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            usedRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

            using (var stream = new MemoryStream())
            {
                workbook.SaveAs(stream);
                return stream.ToArray();
            }
        }
    }

    public async Task ImportComponentsFromExcelAsync(Stream fileStream, string imoNo)
    {
        var vessel = await _context.Vessels.FirstOrDefaultAsync(v => v.ImoNo == imoNo);
        if (vessel == null) throw new Exception($"Vessel with IMO '{imoNo}' not found");
        int vesselId = vessel.Id;

        using (var workbook = new XLWorkbook(fileStream))
        {
            var worksheet = workbook.Worksheet(1);
            var lastRow = worksheet.LastRowUsed()?.RowNumber();
            if (lastRow == null) return;

            var rowErrors = new List<string>();

            // 1. FIRST PASS: group all valid rows by SYS_ID.
            //    Rows with the same SYS_ID belong to the same existing component
            //    and may represent multiple hazardous materials or locations.
            //    Rows with SYS_ID = 0 have no existing record and each create a new component.
            var existingGroups = new Dictionary<int, List<int>>(); // SYS_ID → row numbers
            var newRows = new List<int>();

            for (int i = 4; i <= lastRow.Value; i++)
            {
                if (worksheet.Row(i).Cell(ExcelColumnIndices.EquipmentName).IsEmpty()) continue;
                int.TryParse(worksheet.Row(i).Cell(ExcelColumnIndices.SystemId).GetValue<string>(), out int compId);
                if (compId > 0)
                {
                    if (!existingGroups.ContainsKey(compId))
                        existingGroups[compId] = new List<int>();
                    existingGroups[compId].Add(i);
                }
                else
                {
                    newRows.Add(i);
                }
            }

            // 2. PROCESS EXISTING COMPONENTS — one group per SYS_ID.
            //    Parent fields come from the first row. Materials and locations
            //    are collected across ALL rows in the group so that a component
            //    with 3 hazmat rows ends up with 3 materials after import.
            foreach (var (compId, rowNumbers) in existingGroups)
            {
                try
                {
                    var component = await _context.Components
                        .Include(c => c.ComponentMaterials)
                        .Include(c => c.ComponentLocations)
                        .FirstOrDefaultAsync(c => c.Id == compId);

                    if (component == null)
                    {
                        // ID from Excel no longer exists in DB — treat as a new component
                        component = new Component { VesselId = vesselId };
                        _context.Components.Add(component);
                    }

                    // Update parent fields from the first row of the group
                    UpdateComponentParentFields(component, worksheet.Row(rowNumbers[0]));

                    // Clear existing children — they will be rebuilt from all rows in the group
                    if (component.ComponentMaterials.Any())
                        _context.ComponentMaterials.RemoveRange(component.ComponentMaterials);
                    if (component.ComponentLocations.Any())
                        _context.ComponentLocations.RemoveRange(component.ComponentLocations);

                    // Collect ALL materials from every row in the group
                    foreach (var rowNum in rowNumbers)
                    {
                        var matName = worksheet.Row(rowNum).Cell(ExcelColumnIndices.HazardousMaterial).GetValue<string>();
                        if (string.IsNullOrWhiteSpace(matName)) continue;
                        if (!Enum.TryParse<HazardousMaterial>(matName, ignoreCase: true, out var parsed)) continue;
                        component.ComponentMaterials.Add(new ComponentMaterial
                        {
                            MaterialName = parsed,
                            Mass = GetSafeDecimal(worksheet.Row(rowNum).Cell(ExcelColumnIndices.ValueMass)),
                            Unit = Enum.TryParse<HazardousUnit>(worksheet.Row(rowNum).Cell(ExcelColumnIndices.ValueMassUnit).GetValue<string>(), out var parsedMatUnit) ? parsedMatUnit : HazardousUnit.Kg,
                            PartsWhereUsed = worksheet.Row(rowNum).Cell(ExcelColumnIndices.PartsWhereUsed).GetValue<string>() ?? string.Empty,
                            Remarks = worksheet.Row(rowNum).Cell(ExcelColumnIndices.Remarks).GetValue<string>() ?? string.Empty,
                            LastUpdated = DateTime.UtcNow
                        });
                    }

                    // Collect UNIQUE locations from every row (deduplicate by LocationName).
                    // The same location may appear on multiple rows when a component has
                    // multiple materials — we only want one location record per unique name.
                    var seenLocations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var rowNum in rowNumbers)
                    {
                        var locName = worksheet.Row(rowNum).Cell(ExcelColumnIndices.Location).GetValue<string>();
                        if (string.IsNullOrWhiteSpace(locName) || !seenLocations.Add(locName)) continue;
                        component.ComponentLocations.Add(new ComponentLocation
                        {
                            LocationName = locName,
                            Quantity = GetSafeDecimal(worksheet.Row(rowNum).Cell(ExcelColumnIndices.Quantity)),
                            Unit = Enum.TryParse<HazardousUnit>(worksheet.Row(rowNum).Cell(ExcelColumnIndices.QuantityUnit).GetValue<string>(), out var parsedLocUnit) ? parsedLocUnit : HazardousUnit.Pcs,
                            Remarks = worksheet.Row(rowNum).Cell(ExcelColumnIndices.Remarks).GetValue<string>() ?? string.Empty,
                            LastUpdated = DateTime.UtcNow
                        });
                    }

                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    foreach (var entry in _context.ChangeTracker.Entries().ToList())
                        entry.State = EntityState.Detached;
                    rowErrors.Add($"Component ID {compId}: {ex.InnerException?.Message ?? ex.Message}");
                }
            }

            // 3. PROCESS NEW COMPONENTS — one per row.
            //    There is no SYS_ID to group on, so each row creates its own component.
            foreach (var rowNum in newRows)
            {
                try
                {
                    var row = worksheet.Row(rowNum);
                    var component = new Component { VesselId = vesselId };
                    _context.Components.Add(component);

                    UpdateComponentParentFields(component, row);

                    var locName = row.Cell(ExcelColumnIndices.Location).GetValue<string>();
                    if (!string.IsNullOrWhiteSpace(locName))
                    {
                        component.ComponentLocations.Add(new ComponentLocation
                        {
                            LocationName = locName,
                            Quantity = GetSafeDecimal(row.Cell(ExcelColumnIndices.Quantity)),
                            Unit = Enum.TryParse<HazardousUnit>(row.Cell(ExcelColumnIndices.QuantityUnit).GetValue<string>(), out var parsedLocUnit) ? parsedLocUnit : HazardousUnit.Pcs,
                            Remarks = row.Cell(ExcelColumnIndices.Remarks).GetValue<string>() ?? string.Empty,
                            LastUpdated = DateTime.UtcNow
                        });
                    }

                    var matName = row.Cell(ExcelColumnIndices.HazardousMaterial).GetValue<string>();
                    if (!string.IsNullOrWhiteSpace(matName))
                    {
                        if (Enum.TryParse<HazardousMaterial>(matName, ignoreCase: true, out var parsed))
                        {
                            component.ComponentMaterials.Add(new ComponentMaterial
                            {
                                MaterialName = parsed,
                                Mass = GetSafeDecimal(row.Cell(ExcelColumnIndices.ValueMass)),
                                Unit = Enum.TryParse<HazardousUnit>(row.Cell(ExcelColumnIndices.ValueMassUnit).GetValue<string>(), out var parsedMatUnit) ? parsedMatUnit : HazardousUnit.Kg,
                                PartsWhereUsed = row.Cell(ExcelColumnIndices.PartsWhereUsed).GetValue<string>() ?? string.Empty,
                                Remarks = row.Cell(ExcelColumnIndices.Remarks).GetValue<string>() ?? string.Empty,
                                LastUpdated = DateTime.UtcNow
                            });
                        }
                    }

                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    foreach (var entry in _context.ChangeTracker.Entries().ToList())
                        entry.State = EntityState.Detached;
                    rowErrors.Add($"Row {rowNum}: {ex.InnerException?.Message ?? ex.Message}");
                }
            }

            if (rowErrors.Any())
                throw new Exception($"Import completed with errors:\n{string.Join("\n", rowErrors)}");
        }
    }

    // Extracts and applies the component-level fields from a single Excel row.
    // Called with the first row of each group so parent data is consistent.
    private void UpdateComponentParentFields(Component component, IXLRow row)
    {
        component.ToBeListedIn = row.Cell(ExcelColumnIndices.ToBeListedIn).GetValue<string>() ?? string.Empty;
        string visualVal = (row.Cell(ExcelColumnIndices.SamplingOrVisualCheck).GetValue<string>() ?? string.Empty).ToLower();
        component.VisualCheck = visualVal == "yes" || visualVal.Contains("visual");
        component.EquipmentName = row.Cell(ExcelColumnIndices.EquipmentName).GetValue<string>() ?? string.Empty;
        component.SDoCSupplierName = row.Cell(ExcelColumnIndices.SDoC_Supplier).GetValue<string>() ?? string.Empty;
        component.ManufacturerName = row.Cell(ExcelColumnIndices.Manufacturer).GetValue<string>() ?? string.Empty;
        component.LastUpdated = DateTime.UtcNow;
        // Primary: let ClosedXML parse the cell as a DateTime (works when the cell
        // is a proper Excel date type, which is the case for all exported rows).
        // Fallback: try common string formats for manually typed dates.
        if (row.Cell(ExcelColumnIndices.InstallationDate).TryGetValue(out DateTime installDate))
        {
            component.InstallationDate = DateTime.SpecifyKind(installDate, DateTimeKind.Utc);
        }
        else
        {
            var dateStr = row.Cell(ExcelColumnIndices.InstallationDate).GetValue<string>()?.Trim();
            var formats = new[] { "yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy", "yyyy/MM/dd", "dd-MM-yyyy", "d/M/yyyy", "d-M-yyyy" };
            if (!string.IsNullOrEmpty(dateStr) &&
                DateTime.TryParseExact(dateStr, formats, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out DateTime parsed))
                component.InstallationDate = DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
            else
                component.InstallationDate = null;
        }

        var hazmatDeclaredValue = row.Cell(ExcelColumnIndices.HazmatDeclaredInMD).GetValue<string>()?.Trim();
        if (string.IsNullOrEmpty(hazmatDeclaredValue))
        {
            // The hidden MD metadata field is only populated for exported rows.
            // When users add a new Excel row, infer the flag from whether the row
            // contains a hazardous material entry.
            component.HazmatDeclaredInMD = !string.IsNullOrWhiteSpace(row.Cell(ExcelColumnIndices.HazardousMaterial).GetValue<string>());
        }
        else
        {
            component.HazmatDeclaredInMD = hazmatDeclaredValue.Equals("Yes", StringComparison.OrdinalIgnoreCase);
        }
    }

    private decimal GetSafeDecimal(IXLCell cell)
    {
        if (cell.IsEmpty()) return 0;
        if (cell.DataType == XLDataType.Number) return (decimal)cell.GetDouble();
        if (decimal.TryParse(cell.GetValue<string>(), out decimal result)) return result;
        return 0;
    }
}
