import { IconButton } from "@mui/material";
import { MoreHorizontal } from "lucide-react";
import type { GridColDef } from "@mui/x-data-grid";

export function getProductColumns(
  onMenuOpen: (event: React.MouseEvent<HTMLButtonElement>, id: number) => void
): GridColDef[] {
  return [
    // Flex widths with minWidth so text never completely collapses
    { field: "id", headerName: "No.", flex: 0.5, minWidth: 50 },
    { field: "type", headerName: "Type", flex: 1.5, minWidth: 100 },
    {
      field: "name", headerName: "Name", flex: 2, minWidth: 120,
      renderCell: (p) => (
        <b style={{ textDecoration: p.row.isDeleted ? "line-through" : "none", color: p.row.isDeleted ? "#9e9e9e" : "inherit" }}>
          {p.value}
        </b>
      ),
    },
    { field: "location", headerName: "Location", flex: 1, minWidth: 90 },
    { field: "quantity", headerName: "Qty", flex: 0.5, minWidth: 50 },
    { field: "hazmat", headerName: "Hazmat", flex: 0.8, minWidth: 70 },
    {
      field: "totalWeight", headerName: "Total", flex: 0.8, minWidth: 70,
      // Values are display strings like "12.5 kg" — compare the numeric part,
      // sorting non-numeric entries ("-") to the bottom
      sortComparator: (a: string, b: string) => {
        const na = parseFloat(a);
        const nb = parseFloat(b);
        if (Number.isNaN(na) && Number.isNaN(nb)) return 0;
        if (Number.isNaN(na)) return -1;
        if (Number.isNaN(nb)) return 1;
        return na - nb;
      },
    },
    { field: "whereUsed", headerName: "Where", flex: 1.2, minWidth: 100 },
    { field: "remarks", headerName: "Remarks", flex: 1.5, minWidth: 100 },
    { field: "updatedDate", headerName: "Updated", flex: 1, minWidth: 80 },
    {
      // Fixed width so the action button is never squished
      field: "actions", headerName: "Actions", width: 60, sortable: false, disableColumnMenu: true,
      renderCell: (params) => (
        <IconButton size="small" onClick={(e) => onMenuOpen(e, params.row.id)}>
          <MoreHorizontal size={16} />
        </IconButton>
      ),
    },
  ];
}
