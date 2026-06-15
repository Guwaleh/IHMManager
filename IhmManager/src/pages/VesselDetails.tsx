import { useParams, useNavigate } from "react-router-dom";
import { Box, Typography, Button, Paper, TextField, InputAdornment, Menu, MenuItem } from "@mui/material";
import { DataGrid } from "@mui/x-data-grid";
import { Plus, ChevronLeft, FileDown, Upload, Search, Edit, Trash2, MinusCircle, RotateCcw } from "lucide-react";
import { useVesselProducts } from "../hooks/useVesselProducts";
import { getProductColumns } from "../components/tables/productColumns";
import { LOCATION_OPTIONS } from "../data/locationOptions";

import { useCompany } from "../context/CompanyContext";


export default function VesselDetails() {
  const { imoNo } = useParams();
  const navigate = useNavigate();
  const { canWrite } = useCompany();
  const {
    products, loading, fileInputRef,
    anchorEl,
    startDate, endDate, setStartDate, setEndDate,
    searchText, setSearchText, locationFilter, setLocationFilter, typeFilter, setTypeFilter, hazmatFilter, setHazmatFilter,
    handleExport, handleExportPdf, handleImportClick, handleFileChange,
    handleMenuOpen, handleMenuClose, handleEdit, handleSoftDelete, handleRestore, handleDelete,
    handleApplyFilter, handleClearFilter,
    selectedRowId,
  } = useVesselProducts(imoNo);

  const selectedRow = products.find(p => p.id === selectedRowId);
  const columns = getProductColumns(handleMenuOpen);

  return (
    <Box>
      <Button startIcon={<ChevronLeft />} onClick={() => navigate("/vessel-services")} sx={{ mb: 2, color: "text.secondary" }}>
        Vessel overview
      </Button>

      <Box sx={{ mb: 4 }}>
        <Typography variant="h4" sx={{ fontWeight: 700, color: "#0f172a" }}>Vessel Components</Typography>
        <Typography variant="body2" color="text.secondary">Viewing Vessel ID: {imoNo}</Typography>
      </Box>

      {/* Action Bar */}
      <Box sx={{ display: "flex", gap: 2, mb: 2, justifyContent: "space-between", alignItems: "center", flexWrap: "wrap" }}>

        {/* Filters */}
        <Box sx={{ display: "flex", gap: 1, mb: 2, alignItems: "center", flexWrap: "wrap" }}>
  
      {/* Search Bar - Name only (Client-side filter) */}
      <TextField
        placeholder="Search by name..."
        size="small"
        value={searchText}
        onChange={(e) => setSearchText(e.target.value)}
        sx={{ width: 200, bgcolor: "background.paper" }}
        InputProps={{ 
          startAdornment: (
            <InputAdornment position="start"><Search size={18}/></InputAdornment>
          ) 
        }}
      />

      <TextField label="Type" size="small" value={typeFilter}
       onChange={(e) => setTypeFilter(e.target.value)} sx={{ width: 130 }} />

      {/* Location Dropdown */}
      <TextField
        select
        label="Location"
        size="small"
        value={locationFilter}
        onChange={(e) => setLocationFilter(e.target.value)}
        sx={{ width: 180 }}
        SelectProps={{ native: true }} // Using native for better performance with many options
      >
        <option value=""></option>
        {LOCATION_OPTIONS.map((loc) => (
          <option key={loc} value={loc}>{loc}</option>
        ))}
      </TextField>

      {/* Material (Hazmat) Dropdown */}
      <TextField select label="Hazmat" size="small" value={hazmatFilter} onChange={(e) => setHazmatFilter(e.target.value)} sx={{ width: 120 }} SelectProps={{ native: true }}>
        <option value=""></option>
        <option value="Yes">Yes</option>
        <option value="No hazmat">No</option>
      </TextField>
      

      {/* Date Filters */}
      <TextField label="Start" type="date" size="small" InputLabelProps={{ shrink: true }} value={startDate} onChange={(e) => setStartDate(e.target.value)} sx={{ width: 135 }} />
      <TextField label="End" type="date" size="small" InputLabelProps={{ shrink: true }} value={endDate} onChange={(e) => setEndDate(e.target.value)} sx={{ width: 135 }} />

      <Button variant="contained" onClick={handleApplyFilter} sx={{ height: 40 }}>Filter</Button>
      <Button variant="text" onClick={handleClearFilter} sx={{ height: 40 }}>Clear</Button>
    </Box>

        {/* Right: Action Buttons */}
        <Box sx={{ display: "flex", gap: 2 }}>
          {canWrite && (
            <input
              type="file"
              ref={fileInputRef}
              style={{ display: "none" }}
              onChange={handleFileChange}
              accept=".xlsx, .xls"
            />
          )}
          <Button variant="outlined" onClick={handleExport} startIcon={<FileDown size={18} />}>
            Export Excel
          </Button>
          <Button variant="outlined" onClick={handleExportPdf} startIcon={<FileDown size={18} />}>
            Export PDF
          </Button>
          {canWrite && (
            <Button variant="outlined" onClick={handleImportClick} startIcon={<Upload size={18} />}>
              Import Excel
            </Button>
          )}
          {canWrite && (
            <Button
              variant="contained"
              onClick={() => navigate(`/vessel-services/${imoNo}/add-component`)}
              startIcon={<Plus size={18} />}
              sx={{ bgcolor: "#0a2540" }}
            >
              Add Product
            </Button>
          )}
        </Box>
      </Box>

      <Paper sx={{ height: 600, width: "100%" }}>
        <DataGrid
          rows={products}
          columns={columns}
          loading={loading}
          disableRowSelectionOnClick
          density="compact"
          autosizeOnMount
          autosizeOptions={{
            columns: ['type', 'location', 'quantity', 'hazmat', 'totalWeight', 'updatedDate'],
            includeHeaders: true,
            includeOutliers: true,
          }}
          getRowClassName={(params) => params.row.isDeleted ? "row-soft-deleted" : ""}
          sx={{
            border: 0,
            '& .MuiDataGrid-cell': { fontSize: '0.75rem' },
            '& .MuiDataGrid-columnHeaderTitle': { fontSize: '0.75rem', fontWeight: 700 },
            '& .row-soft-deleted': { opacity: 0.5, textDecoration: 'line-through' },
            '& .row-soft-deleted .MuiDataGrid-cell': { textDecoration: 'line-through' },
          }}
        />
      </Paper>

      <Menu anchorEl={anchorEl} open={Boolean(anchorEl)} onClose={handleMenuClose}>
        {canWrite && !selectedRow?.isDeleted && (
          <MenuItem onClick={handleEdit}>
            <Edit size={16} style={{ marginRight: 8 }} /> Edit
          </MenuItem>
        )}
        {canWrite && !selectedRow?.isDeleted && (
          <MenuItem onClick={handleSoftDelete} sx={{ color: "warning.main" }}>
            <MinusCircle size={16} style={{ marginRight: 8 }} /> Mark as removed
          </MenuItem>
        )}
        {canWrite && selectedRow?.isDeleted && (
          <MenuItem onClick={handleRestore} sx={{ color: "success.main" }}>
            <RotateCcw size={16} style={{ marginRight: 8 }} /> Restore
          </MenuItem>
        )}
        {canWrite && (
          <MenuItem onClick={handleDelete} sx={{ color: "error.main" }}>
            <Trash2 size={16} style={{ marginRight: 8 }} /> Delete permanently
          </MenuItem>
        )}
        {!canWrite && (
          <MenuItem disabled sx={{ fontStyle: "italic", color: "text.secondary" }}>
            Read-only access
          </MenuItem>
        )}
      </Menu>
    </Box>
  );
}
