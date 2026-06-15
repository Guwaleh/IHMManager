import {
  Box, Typography, Button, Paper, TextField, MenuItem,
  FormControl, Select, RadioGroup, Radio, FormControlLabel,
  FormLabel, Divider, Alert,
} from "@mui/material";
import Grid from "@mui/material/Grid";
import { ArrowLeft } from "lucide-react";
import { useComponentForm } from "../hooks/useComponentForm";
import { FileDropzone } from "../components/uploads/FileDropzone";
import { MaterialsTable } from "../components/tables/MaterialsTable";
import { LocationsTable } from "../components/tables/LocationsTable";
import { useCompany } from "../context/CompanyContext";

const radioSx = { color: "#000", "&.Mui-checked": { color: "#000" } };

export default function AddComponent() {
  const form = useComponentForm();
  const { canWrite } = useCompany();

  return (
    <Box sx={{ p: 4, maxWidth: "1200px", margin: "0 auto", pb: 10 }}>

      {/* Read-only banner for spectators */}
      {!canWrite && (
        <Alert severity="warning" sx={{ mb: 3 }}>
          You have <strong>read-only access</strong> to this company. Contact an admin to request write permissions.
        </Alert>
      )}

      {/* Header */}
      <Box sx={{ display: "flex", justifyContent: "space-between", alignItems: "center", mb: 4 }}>
        <Box sx={{ display: "flex", alignItems: "center", gap: 2 }}>
          <Button onClick={() => form.navigate(-1)} startIcon={<ArrowLeft />}>Back</Button>
          <Typography variant="h4" sx={{ fontWeight: 700 }}>
            {form.isEditMode ? "Edit Product" : "Add New Product"}
          </Typography>
        </Box>
        <FormControl sx={{ width: 300 }} size="small">
          <Select
            value={form.vesselId}
            onChange={(e) => form.setVesselId(e.target.value)}
            displayEmpty
            renderValue={(selected) => {
              if (!selected) return <span style={{ color: "#aaa" }}>Select Vessel context...</span>;
              return form.vessels.find(v => v.id === selected)?.name;
            }}
          >
            <MenuItem disabled value=""><em>Select Vessel</em></MenuItem>
            {form.vessels.map((v) => (
              <MenuItem key={v.id} value={v.id ?? ""}>{v.name}</MenuItem>
            ))}
          </Select>
        </FormControl>
      </Box>

      <Paper sx={{ p: 5, borderRadius: 0, boxShadow: "0 2px 10px rgba(0,0,0,0.05)" }}>

        {/* SDoC */}
        <Typography variant="h6" sx={{ fontWeight: 700, mb: 2 }}>Suppliers declaration of conformity (SDoC)</Typography>
        <FileDropzone label="Upload SDoC" files={form.sdocFiles} setFiles={form.setSdocFiles} onViewFile={form.handleViewDocument} />
        <Grid container spacing={2} sx={{ mb: 4 }}>
          <Grid size={{ xs: 12, md: 6 }}>
            <FormLabel sx={{ fontWeight: 600, fontSize: "0.875rem", color: "#000", mb: 0.5, display: "block" }}>*Company name</FormLabel>
            <TextField fullWidth size="small" placeholder="Please enter a company"
              value={form.sdocCompany} onChange={(e) => form.setSdocCompany(e.target.value)} />
          </Grid>
        </Grid>

        <Divider sx={{ my: 4 }} />

        {/* MD + other documents */}
        <Typography variant="h6" sx={{ fontWeight: 700, mb: 2 }}>Material Declaration (MD)</Typography>
        <FileDropzone label="Upload material declaration" files={form.mdFiles} setFiles={form.setMdFiles} onViewFile={form.handleViewDocument} />

        <Typography variant="h6" sx={{ fontWeight: 700, mb: 2 }}>Other Documents</Typography>
        <FileDropzone label="Upload Other documents" files={form.otherFiles} setFiles={form.setOtherFiles} onViewFile={form.handleViewDocument} />

        <Grid container spacing={3} sx={{ mt: 1 }}>
          <Grid size={12}>
            <FormLabel sx={{ fontWeight: 600, fontSize: "0.875rem", color: "#000" }}>*Based on sampling/ visual check?</FormLabel>
            <RadioGroup row value={form.visualCheck} onChange={(e) => form.setVisualCheck(e.target.value)}>
              <FormControlLabel value="yes" control={<Radio sx={radioSx} />} label="Yes" />
              <FormControlLabel value="no" control={<Radio sx={radioSx} />} label="No" />
            </RadioGroup>
          </Grid>

          <Grid size={{ xs: 12, md: 6 }}>
            <FormLabel sx={{ fontWeight: 600, fontSize: "0.875rem", color: "#000", mb: 0.5, display: "block" }}>*Company Name</FormLabel>
            <TextField fullWidth size="small" placeholder="Please enter a company"
              value={form.manufacturer} onChange={(e) => form.setManufacturer(e.target.value)} />
          </Grid>

          <Grid size={{ xs: 12, md: 6 }}>
            <FormLabel sx={{ fontWeight: 600, fontSize: "0.875rem", color: "#000", mb: 0.5, display: "block" }}>*Equipment name</FormLabel>
            <TextField fullWidth size="small" placeholder="Please enter a Equipment name"
              value={form.equipmentName} onChange={(e) => form.setEquipmentName(e.target.value)} />
          </Grid>

          <Grid size={12}>
            <FormLabel sx={{ fontWeight: 600, fontSize: "0.875rem", color: "#000" }}>*Installation date</FormLabel>
            <RadioGroup value={form.installType} onChange={(e) => form.setInstallType(e.target.value)}>
              <Box sx={{ display: "flex", alignItems: "center", mb: 1 }}>
                <FormControlLabel value="date" control={<Radio sx={radioSx} />} label="Date" />
                <TextField type="date" size="small" disabled={form.installType !== "date"}
                  value={form.installDate} onChange={(e) => form.setInstallDate(e.target.value)} sx={{ ml: 2 }} />
              </Box>
              <FormControlLabel value="not_yet" control={<Radio sx={radioSx} />} label="Not yet installed on board" />
            </RadioGroup>
          </Grid>

          <Grid size={12}>
            <FormLabel sx={{ fontWeight: 600, fontSize: "0.875rem", color: "#000" }}>*Hazmat Declared in MD?</FormLabel>
            <RadioGroup row value={form.hazmatDeclared} onChange={form.handleHazmatChange}>
              <FormControlLabel value="yes" control={<Radio sx={radioSx} />} label="Yes" />
              <FormControlLabel value="no" control={<Radio sx={radioSx} />} label="No" />
            </RadioGroup>
          </Grid>

          <Grid size={12}>
            <FormControl component="fieldset" disabled={form.hazmatDeclared === "no"}>
              <FormLabel sx={{ fontWeight: 600, fontSize: "0.875rem", color: "#000" }}>*To be listed in</FormLabel>
              <RadioGroup value={form.listedIn} onChange={(e) => form.setListedIn(e.target.value)}>
                <FormControlLabel value="IHM Part I.1 Paints" control={<Radio sx={radioSx} />} label="IHM Part I.1 Paints" />
                <FormControlLabel value="IHM Part I.2 Machinery & Equipment" control={<Radio sx={radioSx} />} label="IHM Part I.2 Machinery & Equipment" />
                <FormControlLabel value="IHM Part I.3 Systems" control={<Radio sx={radioSx} />} label="IHM Part I.3 Systems" />
              </RadioGroup>
            </FormControl>
          </Grid>
        </Grid>

        <Divider sx={{ my: 4 }} />

        {/* Materials */}
        <Typography variant="h6" sx={{ fontWeight: 700 }}>Declared hazardous materials</Typography>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
          Add one row for each hazmat contained in 1 UNIT of the product
        </Typography>
        <MaterialsTable
          rows={form.materials.rows}
          onAdd={() => form.materials.addRow({ id: Date.now(), materialName: null, mass: 0, unit: "Kg", partsWhereUsed: "", remarks: "" })}
          onRemove={form.materials.removeRow}
          onUpdate={form.materials.updateRow}
        />

        <Divider sx={{ my: 4 }} />

        {/* Locations */}
        <Typography variant="h6" sx={{ fontWeight: 700 }}>Product locations</Typography>
        <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
          Add one row for each location where the product is installed
        </Typography>
        <LocationsTable
          rows={form.locations.rows}
          allLocationOptions={form.allLocationOptions}
          onAdd={() => form.locations.addRow({ id: Date.now(), locationName: "", quantity: 1, unit: "Pcs", remarks: "" })}
          onRemove={form.locations.removeRow}
          onUpdate={form.locations.updateRow}
          onSaveLocation={form.handleSaveLocation}
          onDeleteLocation={form.handleDeleteLocation}
        />

        {/* Footer */}
        <Box sx={{ display: "flex", justifyContent: "flex-end", gap: 2, mt: 8 }}>
          <Button variant="outlined" sx={{ minWidth: 150, borderColor: "#000", color: "#000" }} onClick={() => form.navigate(-1)}>
            Cancel
          </Button>
          <Button variant="contained" sx={{ minWidth: 150, bgcolor: "#000", "&:hover": { bgcolor: "#333" } }}
            onClick={form.handleSubmit} disabled={form.loading || !canWrite}
            title={!canWrite ? "You have read-only access" : undefined}>
            {form.loading ? "Saving..." : "Save"}
          </Button>
        </Box>

      </Paper>
    </Box>
  );
}
