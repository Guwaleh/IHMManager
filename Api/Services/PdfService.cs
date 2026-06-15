using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Api.DAL;
using Api.Models;
using Microsoft.EntityFrameworkCore;
using QuestDocument = QuestPDF.Fluent.Document;

namespace Api.Services;

public class PdfService
{
    private readonly VesselDbContext _context;

    public PdfService(VesselDbContext context)
    {
        _context = context;
    }

    public byte[] ExportComponentsToPdf(string imoNo)
    {
        // Fetch vessel and components
        var vessel = _context.Vessels
            .Include(v => v.Company)
            .FirstOrDefault(v => v.ImoNo == imoNo);

        var components = _context.Components
            .Include(c => c.Vessel)
            .Include(c => c.ComponentMaterials)
            .Include(c => c.ComponentLocations)
            .Include(c => c.Documents)
            .Where(c => c.Vessel!.ImoNo == imoNo && !c.IsDeleted)
            .ToList();

        // IHM Part I sections
        var ihmPartKeys = new[]
        {
            "IHM Part I.1 Paints",
            "IHM Part I.2 Machinery & Equipment",
            "IHM Part I.3 Systems"
        };

        var ihmPartTitles = new Dictionary<string, string>
        {
            ["IHM Part I.1 Paints"] = "1.1 Paints and coating systems and other processed materials containing hazardous materials listed in Annex I & II of the EU SRR",
            ["IHM Part I.2 Machinery & Equipment"] = "1.2 Equipment and machinery containing hazardous materials listed in Annex I & II of the EU SRR",
            ["IHM Part I.3 Systems"] = "1.3 Structure and hull and relevant systems containing hazardous materials listed in Annex I & II of the EU SRR"
        };

        QuestPDF.Settings.License = LicenseType.Community;

        var document = QuestDocument.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape()); // Landscape orientation for better table layout
                page.Margin(1, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(9));

                // Footer at page level
                page.Footer().Row(row =>
                {
                    row.RelativeItem()
                        .Text($"CalmOcean IHM Manager — Generated {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC")
                        .FontSize(7).FontColor(Colors.Grey.Medium);

                    row.ConstantItem(100).AlignRight().Text(text =>
                    {
                        text.Span("Page ").FontSize(7).FontColor(Colors.Grey.Medium);
                        text.CurrentPageNumber().FontSize(7).FontColor(Colors.Grey.Medium);
                        text.Span(" of ").FontSize(7).FontColor(Colors.Grey.Medium);
                        text.TotalPages().FontSize(7).FontColor(Colors.Grey.Medium);
                    });
                });

                page.Content().Column(mainCol =>
                {
                    // Header
                    mainCol.Item().Text("INVENTORY OF HAZARDOUS MATERIALS")
                        .FontSize(18).Bold().AlignCenter();

                    mainCol.Item().PaddingTop(4).Text("PART I - Hazardous materials contained in the ship's structure and equipment")
                        .FontSize(10).SemiBold().AlignCenter();

                    mainCol.Item().PaddingTop(8).Text("DEVELOPED IN ACCORDANCE WITH")
                        .FontSize(8).Bold().AlignCenter();

                    mainCol.Item().PaddingTop(4).Text("- THE REGULATION (EU) NO 1257/2013 OF THE EUROPEAN PARLIAMENT AND OF THE COUNCIL OF 20 NOVEMBER 2013 ON SHIP RECYCLING AND AMENDING REGULATION(EC) NO 1013 / 2006 AND DIRECTIVE 2009 / 16 / EC;")
                        .FontSize(8).AlignCenter();
                    mainCol.Item().Text("- THE HONG KONG INTERNATIONAL CONVENTION FOR THE SAFE AND ENVIRONMENTALLY SOUND RECYCLING OF SHIPS, 2009;")
                        .FontSize(8).AlignCenter();
                    mainCol.Item().Text("- THE RELEVANT IMO GUIDELINES (RESOLUTION MEPC.379(80))")
                        .FontSize(8).AlignCenter();

                    // Ship particulars table
                    mainCol.Item().PaddingTop(12).AlignCenter().Element(container =>
                    {
                        container.Width(520).Column(shipCol =>
                        {
                            shipCol.Item().Text("Particulars of the ship").FontSize(9).Bold().AlignCenter();

                            shipCol.Item().PaddingTop(4).Table(t =>
                            {
                                t.ColumnsDefinition(c =>
                                {
                                    c.RelativeColumn(1);
                                    c.RelativeColumn(2);
                                });

                                static IContainer HeaderCell(IContainer c) =>
                                    c.Background(Colors.Grey.Darken1)
                                        .Border(1)
                                        .BorderColor(Colors.Grey.Lighten2)
                                        .Padding(6);

                                static IContainer BodyCell(IContainer c) =>
                                    c.Border(1)
                                        .BorderColor(Colors.Grey.Lighten2)
                                        .Padding(6);

                                t.Header(header =>
                                {
                                    header.Cell().Element(HeaderCell).Text("Particular").FontColor(Colors.White).Bold().FontSize(8).AlignCenter();
                                    header.Cell().Element(HeaderCell).Text("Detail").FontColor(Colors.White).Bold().FontSize(8).AlignCenter();
                                });

                                void AddRow(string particular, string detail)
                                {
                                    t.Cell().Element(BodyCell).Text(particular).FontSize(8);
                                    t.Cell().Element(BodyCell).Text(detail).FontSize(8);
                                }

                                AddRow("Name of ship", vessel?.Name ?? "-");
                                AddRow("Distinctive number or letters", "-");
                                AddRow("Port of registry / Flag", "-");
                                AddRow("Gross Tonnage", "-");
                                AddRow("IMO number", imoNo);
                                AddRow("Name of shipowner", vessel?.Company?.Name ?? "-");
                                AddRow("Name of shipmanager", "-");
                            });
                        });
                    });

                    // IHM Part sections
                    foreach (var part in ihmPartKeys)
                    {
                        mainCol.Item().PageBreak();

                        var partComponents = components.Where(c => c.ToBeListedIn == part).ToList();

                        mainCol.Item().PaddingTop(10).Text(ihmPartTitles[part])
                            .FontSize(11).Bold().FontColor(Colors.Black);

                        if (partComponents.Count == 0)
                        {
                            mainCol.Item().PaddingLeft(4)
                                .Text("None of the relevant hazardous materials have been identified onboard.")
                                .FontSize(8).Italic().FontColor(Colors.Grey.Medium);
                            continue;
                        }

                        // Table for hazardous materials
                        mainCol.Item().PaddingTop(4).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(30); // SEQ
                                columns.ConstantColumn(40); // No.
                                columns.RelativeColumn(3); // Equipment
                                columns.RelativeColumn(3); // Location
                                columns.ConstantColumn(50); // Quantity
                                columns.ConstantColumn(50); // Unit
                                columns.RelativeColumn(3); // Material
                                columns.ConstantColumn(60); // Approx. Quantity
                                columns.ConstantColumn(50); // Unit
                                columns.RelativeColumn(2); // Where
                                columns.RelativeColumn(3); // Remarks
                            });

                            static IContainer HeaderCell(IContainer c) =>
                                c.Background(Colors.Blue.Darken3)
                                    .Border(1)
                                    .BorderColor(Colors.Grey.Lighten2)
                                    .Padding(6);

                            table.Header(header =>
                            {
                                var headers = new[]
                                {
                                    "SEQ", "No.", "Equipment", "Location", "Quantity", "Unit",
                                    "Material", "Approx. Quantity", "Unit", "Where", "Remarks"
                                };
                                foreach (var h in headers)
                                    header.Cell().Element(HeaderCell)
                                        .Text(h).FontColor(Colors.White).Bold().FontSize(8).AlignCenter();
                            });

                            int seqIndex = 0;
                            bool isEven = false;
                            foreach (var comp in partComponents)
                            {
                                var locations = comp.ComponentLocations.Any()
                                    ? comp.ComponentLocations.ToList()
                                    : new List<ComponentLocation> { new ComponentLocation() };

                                var materials = comp.ComponentMaterials.Any()
                                    ? comp.ComponentMaterials.Cast<ComponentMaterial?>().ToList()
                                    : new List<ComponentMaterial?> { null };

                                foreach (var loc in locations)
                                {
                                    foreach (var mat in materials)
                                    {
                                        isEven = !isEven;
                                        var bg = isEven ? Colors.White : Colors.Grey.Lighten4;
                                        IContainer Cell(IContainer c) => c.Background(bg).Border(1)
                                            .BorderColor(Colors.Grey.Lighten2).Padding(6);

                                        var total = (mat?.Mass != null && loc?.Quantity != null)
                                            ? $"{mat.Mass * loc.Quantity:0.##}"
                                            : "-";

                                        seqIndex++;

                                        var rowValues = new[]
                                        {
                                            seqIndex.ToString(),
                                            comp.Id.ToString(),
                                            comp.EquipmentName ?? "-",
                                            loc?.LocationName ?? "-",
                                            loc?.Quantity != null ? $"x {loc.Quantity:0.##}" : "-",
                                            loc?.Unit.ToDisplayLabel() ?? "-",
                                            mat?.MaterialName?.ToString() ?? "No hazmat declared",
                                            total,
                                            mat?.Unit.ToDisplayLabel() ?? "-",
                                            mat?.PartsWhereUsed ?? "-",
                                            !string.IsNullOrWhiteSpace(loc?.Remarks) ? loc.Remarks : mat?.Remarks ?? "-"
                                        };

                                        for (int i = 0; i < rowValues.Length; i++)
                                        {
                                            var cell = table.Cell().Element(Cell)
                                                .Text(rowValues[i]).FontSize(8);

                                            if (i == 0 || i == 1 || i == 4 || i == 5 || i == 7 || i == 8)
                                                cell.AlignCenter();
                                            else
                                                cell.AlignLeft();
                                        }
                                    }
                                }
                            }
                        });
                    }

                    // No-hazmat section
                    mainCol.Item().PageBreak();

                    var noHazmatComponents = components
                        .Where(c => string.IsNullOrWhiteSpace(c.ToBeListedIn) || c.ToBeListedIn == "-")
                        .ToList();

                    mainCol.Item().PaddingTop(14).Text("Products with no hazmats or below threshold level")
                        .FontSize(11).Bold().FontColor(Colors.Grey.Darken2);

                    if (noHazmatComponents.Count == 0)
                    {
                        mainCol.Item().PaddingLeft(4)
                            .Text("No products to be listed.")
                            .FontSize(8).Italic().FontColor(Colors.Grey.Medium);
                    }
                    else
                    {
                        mainCol.Item().PaddingTop(4).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3); // Equipment Name
                                columns.RelativeColumn(2); // Location
                                columns.RelativeColumn(1); // Qty
                                columns.RelativeColumn(2); // SDoC Supplier
                                columns.RelativeColumn(2); // Manufacturer
                                columns.RelativeColumn(1); // Install Date
                                columns.RelativeColumn(1); // Docs
                            });

                            static IContainer NoHazmatHeaderCell(IContainer c) =>
                                c.Background(Colors.Grey.Darken2)
                                    .Border(1)
                                    .BorderColor(Colors.Grey.Lighten2)
                                    .Padding(6);

                            table.Header(header =>
                            {
                                var headers = new[]
                                {
                                    "Equipment Name", "Location", "Qty",
                                    "SDoC Supplier", "Manufacturer", "Install Date", "Docs"
                                };
                                foreach (var h in headers)
                                    header.Cell().Element(NoHazmatHeaderCell)
                                        .Text(h).FontColor(Colors.White).Bold().FontSize(8).AlignCenter();
                            });

                            bool isEven = false;
                            foreach (var comp in noHazmatComponents)
                            {
                                var locations = comp.ComponentLocations.Any()
                                    ? comp.ComponentLocations.ToList()
                                    : new List<ComponentLocation> { new ComponentLocation() };

                                foreach (var loc in locations)
                                {
                                    isEven = !isEven;
                                    var bg = isEven ? Colors.White : Colors.Grey.Lighten4;
                                    IContainer Cell(IContainer c) => c.Background(bg).Border(1)
                                        .BorderColor(Colors.Grey.Lighten2).Padding(6);

                                    var rowValues = new[]
                                    {
                                        comp.EquipmentName ?? "-",
                                        loc?.LocationName ?? "-",
                                        loc?.Quantity.ToString("0.##") ?? "-",
                                        comp.SDoCSupplierName ?? "-",
                                        comp.ManufacturerName ?? "-",
                                        comp.InstallationDate.HasValue
                                            ? comp.InstallationDate.Value.ToString("yyyy-MM-dd")
                                            : "Not installed",
                                        comp.Documents.Count.ToString()
                                    };

                                    for (int i = 0; i < rowValues.Length; i++)
                                    {
                                        var cell = table.Cell().Element(Cell)
                                            .Text(rowValues[i]).FontSize(8);

                                        if (i == 2 || i == 6)
                                            cell.AlignCenter();
                                        else
                                            cell.AlignLeft();
                                    }
                                }
                            }
                        });
                    }
                });
            });
        });

        return document.GeneratePdf();
    }
}
