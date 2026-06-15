import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom"; 
import { Box, Typography, Button, Paper, TextField, InputAdornment, Menu, MenuItem, IconButton } from "@mui/material";
import { DataGrid, type GridColDef, type GridRenderCellParams } from "@mui/x-data-grid"; 
import { Search, MoreHorizontal, Trash2 } from "lucide-react";
import type { Vessel } from "../models/Vessel";
import { VesselService } from "../services/VesselService";
import AddVesselDialog from "../components/layout/AddVesselDialog";
import { useCompany } from "../context/CompanyContext";
import { useAuth } from "react-oidc-context";

export default function VesselServices() {
  const navigate = useNavigate();
  const auth = useAuth();
  const { selectedCompanyId, canWrite } = useCompany();

  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [loading, setLoading] = useState<boolean>(true);
  const [searchText, setSearchText] = useState("");
  const [isAddDialogOpen, setIsAddDialogOpen] = useState(false);
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null);
  const [selectedRowId, setSelectedRowId] = useState<number | null>(null);

  // Re-fetch whenever the token or selected company changes
  useEffect(() => {
    if (auth.user?.access_token && selectedCompanyId) {
        loadVessels();
    } else {
        setVessels([]);
        setLoading(false);
    }
    }, [auth.user?.access_token, selectedCompanyId]);

  const loadVessels = async () => {
    if (!auth.user?.access_token || !selectedCompanyId) return;
    try {
      setLoading(true);
      const data = await VesselService.getAll(auth.user.access_token, selectedCompanyId);
      setVessels(data);
    } catch (err) {
      console.error(err);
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

  const handleDocumentArchive = () => {
    if (selectedRowId) {
      const vessel = vessels.find(v => v.id === selectedRowId);
      if (vessel) {
        navigate(`/vessel-services/${vessel.imoNo}/document-archive`);
      }
    }
    handleMenuClose();
  };

  const handleDelete = async () => {
    if (selectedRowId && window.confirm("Are you sure you want to delete this vessel?")) {
      try {
        const response = await fetch(`/api/Vessel/delete/${selectedRowId}`, {
            method: 'DELETE',
            headers: { 'Authorization': `Bearer ${auth.user?.access_token}` }
        });
        if (response.ok) loadVessels();
      } catch (error) {
        console.error(error);
      }
    }
    handleMenuClose();
  };

  const filteredVessels = vessels.filter((v) => {
    const matchesSearch = v.name.toLowerCase().includes(searchText.toLowerCase()) || v.imoNo.toString().includes(searchText);
    return matchesSearch;
  });

  const columns: GridColDef<Vessel>[] = [
    { 
      field: "name", headerName: "Vessel", flex: 1, minWidth: 200,
      renderCell: (params: GridRenderCellParams) => (
        <Typography sx={{ fontWeight: 500, color: '#334155' }}>{params.value}</Typography>
      )
    },
    { field: "imoNo", headerName: "IMO No", width: 150 },
    { field: "addedDate", headerName: "IHM Added", width: 180 },    
    { field: "lastUpdated", headerName: "Last Update", width: 180 }, 
    {
      field: "actions", headerName: "Actions", width: 100, sortable: false, align: 'center', headerAlign: 'center',
      renderCell: (params) => (
        <IconButton onClick={(e) => handleMenuOpen(e, params.row.id)}><MoreHorizontal size={20} color="#64748b" /></IconButton>
      ),
    },
  ];

  return (
    <Box>
      <Box sx={{ mb: 4 }}>
        <Typography variant="h4" sx={{ fontWeight: 700, color: "#0f172a", mb: 1 }}>IHM Manager</Typography>
        <Typography variant="h6" component="h5" sx={{ fontWeight: 600, color: "#334155", mb: 2 }}>Vessel overview</Typography>
      </Box>

      <Box sx={{ mb: 3 }}>
        <TextField
          placeholder="Search vessels" size="small" value={searchText} onChange={(e) => setSearchText(e.target.value)}
          sx={{ width: 300, mb: 2, bgcolor: 'white' }}
          InputProps={{ startAdornment: (<InputAdornment position="start"><Search size={18} color="#94a3b8" /></InputAdornment>) }}
        />
        {canWrite && (
          <Box>
            <Button variant="contained" onClick={() => setIsAddDialogOpen(true)} sx={{ bgcolor: "white", color: "#0f172a", border: "1px solid #e2e8f0", fontWeight: 600, textTransform: "none" }}>
              Add Vessel
            </Button>
          </Box>
        )}
      </Box>

      <Paper sx={{ height: 600, width: '100%', boxShadow: '0 1px 3px rgba(0,0,0,0.1)', borderRadius: 0 }}>
        <DataGrid
          rows={filteredVessels}
          columns={columns}
          getRowId={(row) => row.id} 
          loading={loading}
          initialState={{ pagination: { paginationModel: { page: 0, pageSize: 10 } } }}
          pageSizeOptions={[10, 20]}
          disableRowSelectionOnClick
          onRowClick={(params) => {
            navigate(`/vessel-services/${params.row.imoNo}`); 
          }}
          sx={{ 
            border: 0, 
            cursor: 'pointer', 
            height: '100%', 
            flex: 1,
            '& .MuiDataGrid-columnHeaders': { backgroundColor: '#f8fafc', color: '#475569', fontWeight: 700 }, 
            '& .MuiDataGrid-row:hover': { backgroundColor: '#f1f5f9' } 
          }}
        />
      </Paper>

      {selectedCompanyId && (
        <AddVesselDialog
            open={isAddDialogOpen}
            onClose={() => setIsAddDialogOpen(false)}
            onVesselAdded={loadVessels}
            companyId={selectedCompanyId.toString()}
        />
      )}

      <Menu anchorEl={anchorEl} open={Boolean(anchorEl)} onClose={handleMenuClose}>
        <MenuItem onClick={handleDocumentArchive}>Document archive</MenuItem>
        {canWrite && (
          <MenuItem onClick={handleDelete} sx={{ color: "error.main" }}>
            <Trash2 size={16} style={{ marginRight: 8 }} /> Delete
          </MenuItem>
        )}
      </Menu>
    </Box>
  );
}