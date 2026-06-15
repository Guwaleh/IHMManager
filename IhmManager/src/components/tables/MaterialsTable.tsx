import {
  Table, TableBody, TableCell, TableContainer,
  TableHead, TableRow, TextField, IconButton, Button, Alert,
  Autocomplete, Tooltip,
} from "@mui/material";
import { Plus, Trash2, TriangleAlert } from "lucide-react";
import type { MaterialRow, HazardousMaterial, HazardousUnit } from "../../models/Component";
import { MATERIAL_OPTIONS, type MaterialOption } from "../../data/materialOptions";
import { UNIT_OPTIONS } from "../../data/unitOptions";

interface MaterialsTableProps {
  rows: MaterialRow[];
  onAdd: () => void;
  onRemove: (id: number) => void;
  onUpdate: (id: number, field: keyof MaterialRow, value: MaterialRow[keyof MaterialRow]) => void;
}

/** Returns true if this row exceeds (or has no) threshold and should be flagged */
function isRowFlagged(row: MaterialRow, option: MaterialOption | undefined): boolean {
  if (!option) return false;
  if (option.threshold === null) return true; // no threshold = always a concern
  const mass = Number(row.mass);
  if (!mass || mass <= 0) return false;
  return row.unit === option.thresholdUnit && mass > option.threshold;
}

export function MaterialsTable({ rows, onAdd, onRemove, onUpdate }: MaterialsTableProps) {
  const rowsWithOptions = rows.map((row) => ({
    row,
    option: MATERIAL_OPTIONS.find((o) => o.value === row.materialName),
  }));

  const anyAnnexIFlagged = rowsWithOptions.some(
    ({ row, option }) => option?.annex === "Annex I" && isRowFlagged(row, option)
  );
  const anyFlagged = rowsWithOptions.some(({ row, option }) => isRowFlagged(row, option));

  return (
    <>
      <TableContainer sx={{ border: "1px solid #e2e8f0", mb: 2 }}>
        <Table size="small">
          <TableHead sx={{ bgcolor: "#f8fafc" }}>
            <TableRow>
              <TableCell width="30%">*Material</TableCell>
              <TableCell width="15%">*Mass</TableCell>
              <TableCell width="15%">*Unit</TableCell>
              <TableCell width="20%">*Parts where used</TableCell>
              <TableCell width="15%">*Remarks</TableCell>
              <TableCell width="5%" />
            </TableRow>
          </TableHead>
          <TableBody>
            {rowsWithOptions.map(({ row, option }) => {
              const flagged = isRowFlagged(row, option);
              return (
                <TableRow key={row.id} sx={flagged ? { bgcolor: "#fff3e0" } : undefined}>
                  <TableCell>
                    <Autocomplete
                      size="small"
                      options={MATERIAL_OPTIONS}
                      groupBy={(o) => o.annex}
                      getOptionLabel={(o) => o.label}
                      value={MATERIAL_OPTIONS.find((o) => o.value === row.materialName) ?? null}
                      onChange={(_, selected) =>
                        onUpdate(row.id, "materialName", (selected?.value as HazardousMaterial) ?? null)
                      }
                      renderInput={(params) => (
                        <TextField
                          {...params}
                          variant="standard"
                          placeholder="Select material"
                          InputProps={{
                            ...params.InputProps,
                            startAdornment: flagged ? (
                              <Tooltip title={`Threshold: ${option?.thresholdLabel}`}>
                                <TriangleAlert size={16} color="#e65100" style={{ marginRight: 4, flexShrink: 0 }} />
                              </Tooltip>
                            ) : undefined,
                          }}
                        />
                      )}
                      isOptionEqualToValue={(o, v) => o.value === v.value}
                    />
                  </TableCell>
                  <TableCell>
                    <TextField fullWidth size="small" variant="standard" type="number"
                      value={row.mass}
                      onChange={(e) => onUpdate(row.id, "mass", e.target.value as unknown as number)} />
                  </TableCell>
                  <TableCell>
                    {/* Strict dropdown — no free typing, unit must be a HazardousUnit */}
                    <Autocomplete
                      size="small"
                      options={UNIT_OPTIONS}
                      getOptionLabel={(o) => o.label}
                      value={UNIT_OPTIONS.find((o) => o.value === row.unit) ?? UNIT_OPTIONS[0]}
                      onChange={(_, selected) =>
                        onUpdate(row.id, "unit", (selected?.value as HazardousUnit) ?? null)
                      }
                      isOptionEqualToValue={(o, v) => o.value === v.value}
                      renderInput={(params) => (
                        <TextField
                          {...params}
                          variant="standard"
                          placeholder="Unit"
                          inputProps={{ ...params.inputProps, readOnly: true }}
                        />
                      )}
                      disableClearable
                    />
                  </TableCell>
                  <TableCell>
                    <TextField fullWidth size="small" variant="standard"
                      value={row.partsWhereUsed}
                      onChange={(e) => onUpdate(row.id, "partsWhereUsed", e.target.value)} />
                  </TableCell>
                  <TableCell>
                    <TextField fullWidth size="small" variant="standard"
                      value={row.remarks}
                      onChange={(e) => onUpdate(row.id, "remarks", e.target.value)} />
                  </TableCell>
                  <TableCell>
                    <IconButton size="small" color="error" onClick={() => onRemove(row.id)}>
                      <Trash2 size={16} />
                    </IconButton>
                  </TableCell>
                </TableRow>
              );
            })}
          </TableBody>
        </Table>
      </TableContainer>

      <Button variant="outlined" startIcon={<Plus size={16} />} onClick={onAdd} sx={{ color: "#000", borderColor: "#000", mb: anyFlagged ? 2 : 0 }}>
        Add material
      </Button>

      {anyAnnexIFlagged && (
        <Alert severity="error" icon={<TriangleAlert size={18} />} sx={{ mt: 1 }}>
          <strong>Warning:</strong> Product contains a prohibited/restricted hazardous material, which is listed in Annex I to the EU SRR.
          Make sure you are in compliance with EU SRR and product is not a new installation.
        </Alert>
      )}

      {anyFlagged && !anyAnnexIFlagged && (
        <Alert severity="warning" icon={<TriangleAlert size={18} />} sx={{ mt: 1 }}>
          <strong>Warning:</strong> One or more declared materials exceed or have no defined threshold value per EU SRR / HKC Appendix 2.
          Review quantities and ensure compliance.
        </Alert>
      )}
    </>
  );
}
