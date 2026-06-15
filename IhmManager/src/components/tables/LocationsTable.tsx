import { useState } from "react";
import {
  Table, TableBody, TableCell, TableContainer,
  TableHead, TableRow, TextField, IconButton, Button,
  Autocomplete, Box, Dialog, DialogTitle, DialogContent,
  DialogContentText, DialogActions,
} from "@mui/material";
import { Plus, Trash2 } from "lucide-react";
import type { LocationRow, HazardousUnit } from "../../models/Component";
import { LOCATION_OPTIONS } from "../../data/locationOptions";
import { UNIT_OPTIONS } from "../../data/unitOptions";

interface LocationsTableProps {
  rows: LocationRow[];
  allLocationOptions: string[];          // predefined + vessel-saved merged
  onAdd: () => void;
  onRemove: (id: number) => void;
  onUpdate: (id: number, field: keyof LocationRow, value: LocationRow[keyof LocationRow]) => void;
  onSaveLocation: (name: string) => void;
  onDeleteLocation: (name: string) => void;
}

export function LocationsTable({
  rows,
  allLocationOptions,
  onAdd,
  onRemove,
  onUpdate,
  onSaveLocation,
  onDeleteLocation,
}: LocationsTableProps) {
  const [confirmDelete, setConfirmDelete] = useState<string | null>(null);

  const isCustom = (name: string) => !LOCATION_OPTIONS.includes(name);
  const isNew = (name: string) =>
    name.trim().length > 0 && !allLocationOptions.includes(name.trim());

  return (
    <>
      <TableContainer sx={{ border: "1px solid #e2e8f0", mb: 2 }}>
        <Table size="small">
          <TableHead sx={{ bgcolor: "#f8fafc" }}>
            <TableRow>
              <TableCell width="35%">Location</TableCell>
              <TableCell width="15%">Quantity</TableCell>
              <TableCell width="15%">Unit</TableCell>
              <TableCell width="30%">Remarks</TableCell>
              <TableCell width="5%" />
            </TableRow>
          </TableHead>
          <TableBody>
            {rows.map((row) => (
              <TableRow key={row.id}>
                <TableCell>
                  <Autocomplete
                    freeSolo
                    forcePopupIcon
                    size="small"
                    options={allLocationOptions}
                    value={row.locationName ?? ""}
                    onInputChange={(_, newValue) =>
                      onUpdate(row.id, "locationName", newValue)
                    }
                    renderOption={(props, option) => (
                      <li {...props} key={option} style={{ display: "flex", justifyContent: "space-between", alignItems: "center", paddingRight: 4 }}>
                        <span>{option}</span>
                        {isCustom(option) && (
                          <IconButton
                            size="small"
                            onClick={(e) => {
                              e.stopPropagation();
                              setConfirmDelete(option);
                            }}
                            sx={{ ml: 1, color: "error.main" }}
                          >
                            <Trash2 size={14} />
                          </IconButton>
                        )}
                      </li>
                    )}
                    renderInput={(params) => (
                      <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
                        <TextField
                          {...params}
                          variant="standard"
                          placeholder="Select or type location"
                          sx={{ flex: 1 }}
                        />
                        {isNew(row.locationName ?? "") && (
                          <Button
                            size="small"
                            variant="contained"
                            sx={{ bgcolor: "#000", "&:hover": { bgcolor: "#333" }, whiteSpace: "nowrap", minWidth: "auto", px: 1.5 }}
                            onMouseDown={(e) => e.preventDefault()}
                            onClick={() => onSaveLocation((row.locationName ?? "").trim())}
                          >
                            Save
                          </Button>
                        )}
                      </Box>
                    )}
                  />
                </TableCell>
                <TableCell>
                  <TextField
                    fullWidth size="small" variant="standard" type="number"
                    value={row.quantity}
                    onChange={(e) => onUpdate(row.id, "quantity", e.target.value as unknown as number)}
                  />
                </TableCell>
                <TableCell>
                  {/* Strict dropdown — no free typing */}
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
                  <TextField
                    fullWidth size="small" variant="standard"
                    value={row.remarks}
                    onChange={(e) => onUpdate(row.id, "remarks", e.target.value)}
                  />
                </TableCell>
                <TableCell>
                  <IconButton size="small" color="error" onClick={() => onRemove(row.id)}>
                    <Trash2 size={16} />
                  </IconButton>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>

      <Button variant="outlined" startIcon={<Plus size={16} />} onClick={onAdd} sx={{ color: "#000", borderColor: "#000" }}>
        Add location
      </Button>

      {/* Confirmation dialog for deleting a custom location */}
      <Dialog open={!!confirmDelete} onClose={() => setConfirmDelete(null)}>
        <DialogTitle>Delete custom location?</DialogTitle>
        <DialogContent>
          <DialogContentText>
            Are you sure you want to delete <strong>{confirmDelete}</strong> from this vessel's saved locations?
            This cannot be undone.
          </DialogContentText>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setConfirmDelete(null)}>Cancel</Button>
          <Button
            color="error"
            variant="contained"
            onClick={() => {
              if (confirmDelete) onDeleteLocation(confirmDelete);
              setConfirmDelete(null);
            }}
          >
            Delete
          </Button>
        </DialogActions>
      </Dialog>
    </>
  );
}
