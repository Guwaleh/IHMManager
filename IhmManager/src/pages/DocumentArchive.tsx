import { useState, useEffect } from "react";
import { useParams, useNavigate } from "react-router-dom";
import { Box, Typography, Button, Paper, IconButton, Menu, MenuItem, TextField, Dialog, DialogTitle, DialogContent, DialogActions, FormControl, InputLabel, Select } from "@mui/material";
import { DataGrid, type GridColDef } from "@mui/x-data-grid";
import { Upload, Download, Trash2, MoreHorizontal, ChevronLeft } from "lucide-react";
import { useAuth } from "react-oidc-context";
import { useCompany } from "../context/CompanyContext";
import { DocumentService } from "../services/DocumentService";
import { ComponentService } from "../services/ComponentService";

// Converts raw bytes into readable KB/MB strings
const formatBytes = (bytes: number | string) => {
  const parsedBytes = Number(bytes);
  if (!parsedBytes || parsedBytes === 0) return '0 Bytes';
  const k = 1024;
  const sizes = ['Bytes', 'KB', 'MB', 'GB'];
  const i = Math.floor(Math.log(parsedBytes) / Math.log(k));
  return parseFloat((parsedBytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
};

interface DocumentItem {
  id: number;
  fileName: string;
  type: string;
  fileSize: number; // raw bytes — formatted only for display so sorting stays numeric
  uploadedDate: string;
}

export default function DocumentArchive() {
  const { imoNo } = useParams();
  const navigate = useNavigate();
  const auth = useAuth();
  const { selectedCompanyId, canWrite } = useCompany();

  const [documents, setDocuments] = useState<DocumentItem[]>([]);
  const [loading, setLoading] = useState(false);

  const [docStartDate, setDocStartDate] = useState("");
  const [docEndDate, setDocEndDate] = useState("");
  const [docCategory, setDocCategory] = useState(""); // "" | "sdoc" | "md" | "other"

  const [uploadModalOpen, setUploadModalOpen] = useState(false);
  const [vesselComponents, setVesselComponents] = useState<any[]>([]);
  const [uploading, setUploading] = useState(false);
  
  const [uploadForm, setUploadForm] = useState({
    componentId: "",
    category: "",
    file: null as File | null
  });
  
  // Menu state for the uniform action button
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null);
  const [selectedRowId, setSelectedRowId] = useState<number | null>(null);

  useEffect(() => {
    if (auth.user?.access_token && selectedCompanyId && imoNo) {
      loadDocuments();
    }
  }, [auth.user?.access_token, selectedCompanyId, imoNo]);

  const loadDocuments = async () => {
    if (!auth.user?.access_token || !imoNo) return;

    setLoading(true);
    try {
      const data = await DocumentService.getAllForVessel(imoNo, auth.user.access_token, docStartDate, docEndDate, docCategory);
      setDocuments(data);
    } catch (error) {
      console.error("Failed to load documents", error);
    } finally {
      setLoading(false);
    }
  };

  // Open modal and fetch components for the dropdown
  const handleOpenUpload = async () => {
    setUploadModalOpen(true);
    if (imoNo && vesselComponents.length === 0) {
      try {
        const token = auth.user?.access_token;
        const data = await ComponentService.getByImo(imoNo, token);
        setVesselComponents(data);
      } catch (error) {
        console.error("Failed to load components for dropdown", error);
      }
    }
  };

  // Submit the form
  const handleUploadSubmit = async () => {
    if (!uploadForm.componentId || !uploadForm.category || !uploadForm.file) {
      alert("Please select a component, category, and file.");
      return;
    }

    setUploading(true);
    try {
      const token = auth.user?.access_token;

      // DocumentService.sync expects one array per category; only the
      // selected category gets the file
      const filesPayload: any = { sdoc: [], md: [], other: [] };
      filesPayload[uploadForm.category].push({
        name: uploadForm.file.name,
        file: uploadForm.file
      });

      await DocumentService.sync(
        Number(uploadForm.componentId),
        filesPayload,
        [],
        token
      );

      setUploadModalOpen(false);
      setUploadForm({ componentId: "", category: "", file: null });
      loadDocuments();

    } catch (error) {
      console.error("Upload failed", error);
      alert("Failed to upload document.");
    } finally {
      setUploading(false);
    }
  };

  const handleClearFilters = async () => {
    setDocStartDate("");
    setDocEndDate("");
    setDocCategory("");

    if (!imoNo) return;
    try {
      setLoading(true);
      const token = auth.user?.access_token;
      if (!token) throw new Error("No token available");

      // Fetch with empty filters directly instead of waiting for state to update
      const data = await DocumentService.getAllForVessel(imoNo, token, "", "", "");
      setDocuments(data);
    } catch (error) {
      console.error("Error loading documents:", error);
    } finally {
      setLoading(false);
    }
  };

  const handleMenuOpen = (event: React.MouseEvent<HTMLButtonElement>, id: number) => {
    event.stopPropagation();
    setAnchorEl(event.currentTarget);
    setSelectedRowId(id);
  };

  const handleMenuClose = () => {
    setAnchorEl(null);
    setSelectedRowId(null);
  };

  const selectedDoc = documents.find(d => d.id === selectedRowId);

  const handleDownload = async () => {
    if (!selectedRowId || !selectedDoc) return;

    try {
      const token = auth.user?.access_token;
      await DocumentService.download(selectedRowId, selectedDoc.fileName, token);
    } catch (error) {
      console.error("Error downloading file:", error);
      alert("Failed to download the document.");
    } finally {
      handleMenuClose();
    }
  };

  const handleDelete = async () => {
    if (!selectedRowId) return;

    if (window.confirm("Are you sure you want to permanently delete this document?")) {
      try {
        const token = auth.user?.access_token;
        await DocumentService.delete(selectedRowId, token);
      } catch (error) {
        console.error("Error deleting file:", error);
        alert("Failed to delete the document.");
      }
    }
    loadDocuments();
    handleMenuClose();
  };

  const columns: GridColDef<DocumentItem>[] = [
    { field: "fileName", headerName: "File name", flex: 1, minWidth: 250 },
    { field: "type", headerName: "Type", width: 120 },
    {
      field: "fileSize", headerName: "File Size", width: 120,
      valueFormatter: (value: number) => formatBytes(value),
    },
    { field: "uploadedDate", headerName: "Uploaded date", width: 150 },
    {
      field: "actions", headerName: "Actions", width: 100, sortable: false, align: 'center', headerAlign: 'center',
      renderCell: (params) => (
        <IconButton onClick={(e) => handleMenuOpen(e, params.row.id)}>
          <MoreHorizontal size={20} color="#64748b" />
        </IconButton>
      ),
    },
  ];

  return (
    <Box>
      <Button startIcon={<ChevronLeft />} onClick={() => navigate("/vessel-services")} sx={{ mb: 2, color: "text.secondary" }}>
        Vessel overview
      </Button>

      <Box sx={{ mb: 4 }}>
        <Typography variant="h4" sx={{ fontWeight: 700, color: "#0f172a" }}>Vessel Archive</Typography>
        <Typography variant="body2" color="text.secondary">Viewing Vessel ID: {imoNo}</Typography>
      </Box>

      <Box sx={{ display: "flex", gap: 1, mb: 2, alignItems: "center" }}>
        <TextField 
          select 
          size="small" 
          value={docCategory} 
          onChange={(e) => setDocCategory(e.target.value)} 
          sx={{ width: 150 }} 
          SelectProps={{ native: true }}
        >
          <option value="">All Categories</option>
          <option value="sdoc">SDOC</option>
          <option value="md">MD</option>
          <option value="other">Other</option>
        </TextField>

        <TextField 
          label="Start Date" 
          type="date" 
          size="small" 
          InputLabelProps={{ shrink: true }} 
          value={docStartDate} 
          onChange={(e) => setDocStartDate(e.target.value)} 
          sx={{ width: 140 }} 
        />

        <TextField 
          label="End Date" 
          type="date" 
          size="small" 
          InputLabelProps={{ shrink: true }} 
          value={docEndDate} 
          onChange={(e) => setDocEndDate(e.target.value)} 
          sx={{ width: 140 }} 
        />

        <Button variant="contained" onClick={loadDocuments}>Filter Documents</Button>
        <Button variant="outlined" onClick={handleClearFilters} sx={{ height: 40 }}> Clear Filters </Button>
      </Box>

      {canWrite && (
        <Box sx={{ mb: 3 }}>
          <Button
            variant="contained"
            startIcon={<Upload size={18} />}
            sx={{ bgcolor: "white", color: "#0f172a", border: "1px solid #e2e8f0", fontWeight: 600, textTransform: "none" }}
            onClick={handleOpenUpload}
          >
            Upload file
          </Button>
        </Box>
      )}

      <Paper sx={{ height: 600, width: '100%', boxShadow: '0 1px 3px rgba(0,0,0,0.1)', borderRadius: 0 }}>
        <DataGrid
          rows={documents}
          columns={columns}
          loading={loading}
          disableRowSelectionOnClick
          initialState={{ pagination: { paginationModel: { page: 0, pageSize: 10 } } }}
          pageSizeOptions={[10, 20]}
          sx={{ 
            border: 0, 
            height: '100%',
            flex: 1,
            '& .MuiDataGrid-columnHeaders': { backgroundColor: '#f8fafc', color: '#475569', fontWeight: 700 }, 
            '& .MuiDataGrid-row:hover': { backgroundColor: '#f1f5f9' } 
          }}
          slots={{
             noRowsOverlay: () => (
                 <Box sx={{ display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', height: '100%', color: '#94a3b8' }}>
                     <Typography>No Data</Typography>
                 </Box>
             )
          }}
        />
      </Paper>

      <Menu anchorEl={anchorEl} open={Boolean(anchorEl)} onClose={handleMenuClose}>
        <MenuItem onClick={handleDownload} sx={{ color: "#0f172a" }}>
          <Download size={16} style={{ marginRight: 8, color: "#0284c7" }} /> Download
        </MenuItem>
        {canWrite && (
          <MenuItem onClick={handleDelete} sx={{ color: "error.main" }}>
            <Trash2 size={16} style={{ marginRight: 8 }} /> Delete
          </MenuItem>
        )}
      </Menu>

      <Dialog open={uploadModalOpen} onClose={() => setUploadModalOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle sx={{ fontWeight: 700, color: "#0f172a" }}>Upload Document</DialogTitle>
        <DialogContent sx={{ display: "flex", flexDirection: "column", gap: 3, mt: 1 }}>
          
          <FormControl fullWidth size="small">
            <InputLabel>Linked Component</InputLabel>
            <Select
            value={uploadForm.componentId}
            label="Linked Component"
            onChange={(e) => setUploadForm({ ...uploadForm, componentId: e.target.value })}
          >
            {vesselComponents.map((c: any) => (
              <MenuItem key={c.id} value={c.id}>
                {c.equipmentName || `Unnamed Component (ID: ${c.id})`}
              </MenuItem>
            ))}
          </Select>
          </FormControl>

          <FormControl fullWidth size="small">
            <InputLabel>Document Category</InputLabel>
            <Select
              value={uploadForm.category}
              label="Document Category"
              onChange={(e) => setUploadForm({ ...uploadForm, category: e.target.value })}
            >
              <MenuItem value="sdoc">SDOC</MenuItem>
              <MenuItem value="md">MD</MenuItem>
              <MenuItem value="other">Other</MenuItem>
            </Select>
          </FormControl>

          <Button variant="outlined" component="label" sx={{ height: 50, borderStyle: "dashed" }}>
            {uploadForm.file ? uploadForm.file.name : "Click to Browse File"}
            <input 
              type="file" 
              hidden 
              onChange={(e) => setUploadForm({ ...uploadForm, file: e.target.files?.[0] || null })} 
            />
          </Button>

        </DialogContent>
        <DialogActions sx={{ p: 3, pt: 0 }}>
          <Button onClick={() => setUploadModalOpen(false)} color="inherit">Cancel</Button>
          <Button 
            variant="contained" 
            onClick={handleUploadSubmit} 
            disabled={uploading || !uploadForm.file || !uploadForm.componentId || !uploadForm.category}
            sx={{ bgcolor: "#0a2540" }}
          >
            {uploading ? "Uploading..." : "Upload File"}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
}