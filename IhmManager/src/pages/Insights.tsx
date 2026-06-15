import { useState, useEffect } from "react";
import {
    Box, Typography, Paper, Chip, Button, Dialog,
    DialogTitle, DialogContent, Table, TableBody,
    TableCell, TableHead, TableRow, Alert
} from "@mui/material";
import { DataGrid, type GridColDef, type GridRenderCellParams, type GridPaginationModel } from "@mui/x-data-grid";
import { useAuth } from "react-oidc-context";
import { useCompany } from "../context/CompanyContext";

interface AuditLogEntry {
    id: string;
    userId: string;
    type: string;
    tableName: string;
    primaryKey: string;
    oldValues: string | null;
    newValues: string | null;
    timestamp: string;
}

export default function Insights() {
    const auth = useAuth();
    const { selectedCompanyId, availableCompanies, canWrite } = useCompany();

    const [logs, setLogs] = useState<AuditLogEntry[]>([]);
    const [totalRowCount, setTotalRowCount] = useState(0);
    const [loading, setLoading] = useState(false);
    const [paginationModel, setPaginationModel] = useState<GridPaginationModel>({ page: 0, pageSize: 50 });
    const [selectedLog, setSelectedLog] = useState<AuditLogEntry | null>(null);

    useEffect(() => {
        if (canWrite && selectedCompanyId && auth.user?.access_token) {
            fetchLogs();
        }
    }, [canWrite, selectedCompanyId, auth.user?.access_token, paginationModel.page, paginationModel.pageSize]);

    // Access gate must come after the hooks above — React requires hooks to run
    // unconditionally on every render
    if (!canWrite) {
        return (
            <Box sx={{ p: 4 }}>
                <Alert severity="error">Access Denied. This page is not available for Spectators.</Alert>
            </Box>
        );
    }

    const fetchLogs = async () => {
        setLoading(true);
        try {
            const res = await fetch(`/api/Audit/company/${selectedCompanyId}?page=${paginationModel.page}&pageSize=${paginationModel.pageSize}`, {
                headers: { "Authorization": `Bearer ${auth.user?.access_token}` }
            });
            if (!res.ok) throw new Error("Failed to fetch logs");

            const data = await res.json();
            setLogs(data.logs);
            setTotalRowCount(data.totalCount);
        } catch (error) {
            console.error("Failed to load audit logs", error);
        } finally {
            setLoading(false);
        }
    };

    const columns: GridColDef<AuditLogEntry>[] = [
        {
            field: "timestamp", headerName: "When", width: 200,
            renderCell: (p: GridRenderCellParams<AuditLogEntry>) => new Date(p.row.timestamp).toLocaleString()
        },
        { field: "userId", headerName: "Who (User ID)", width: 200 },
        {
            field: "type", headerName: "Action", width: 120,
            renderCell: (p: GridRenderCellParams<AuditLogEntry>) => (
                <Chip size="small" label={p.row.type}
                    color={p.row.type === "Create" ? "success" : p.row.type === "Update" ? "warning" : "error"}
                />
            )
        },
        { field: "tableName", headerName: "Target", width: 200 },
        {
            field: "id", headerName: "Forensics", width: 150, sortable: false,
            renderCell: (p: GridRenderCellParams<AuditLogEntry>) => (
                <Button size="small" variant="outlined" onClick={() => setSelectedLog(p.row)}>View Diff</Button>
            )
        }
    ];

    const formatValue = (value: unknown): string => {
        if (value === null || value === undefined) return "—";
        const str = String(value);
        if (/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}/.test(str)) {
            const date = new Date(str);
            if (!isNaN(date.getTime())) return date.toLocaleString();
        }
        return str;
    };

    const renderDiffTable = () => {
        if (!selectedLog) return null;

        const oldData = selectedLog.oldValues ? JSON.parse(selectedLog.oldValues) : {};
        const newData = selectedLog.newValues ? JSON.parse(selectedLog.newValues) : {};
        const allKeys = Array.from(new Set([...Object.keys(oldData), ...Object.keys(newData)]));

        return (
            <Table size="small">
                <TableHead>
                    <TableRow>
                        <TableCell><b>Field</b></TableCell>
                        <TableCell><b>Old Value</b></TableCell>
                        <TableCell><b>New Value</b></TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {allKeys.map(key => (
                        <TableRow key={key}>
                            <TableCell>{key}</TableCell>
                            <TableCell sx={{ color: 'error.main', textDecoration: oldData[key] !== newData[key] ? 'line-through' : 'none' }}>
                                {formatValue(oldData[key])}
                            </TableCell>
                            <TableCell sx={{ color: 'success.main', fontWeight: 'bold' }}>
                                {formatValue(newData[key])}
                            </TableCell>
                        </TableRow>
                    ))}
                </TableBody>
            </Table>
        );
    };

    const currentCompany = availableCompanies.find(c => c.id === selectedCompanyId);
    const companyName = currentCompany?.name || `Selected Company`;

    return (
        <Box sx={{ p: 4, maxWidth: "1400px", margin: "0 auto" }}>
            <Typography variant="h4" sx={{ mb: 1, fontWeight: 700, color: "#0f172a" }}>Organization Audit Log</Typography>
            <Typography variant="body1" color="text.secondary" sx={{ mb: 4 }}>
                Read-only forensic timeline. Displaying isolated logs for <b>"{companyName}"</b>
            </Typography>

            <Paper sx={{ height: 650, width: '100%', boxShadow: '0 4px 6px -1px rgb(0 0 0 / 0.1)' }}>
                <DataGrid
                    rows={logs}
                    columns={columns}
                    rowCount={totalRowCount}
                    loading={loading}
                    pageSizeOptions={[50, 100]}
                    paginationModel={paginationModel}
                    paginationMode="server"
                    onPaginationModelChange={setPaginationModel}
                    disableRowSelectionOnClick
                    sx={{ border: 0, '& .MuiDataGrid-columnHeaders': { backgroundColor: '#f8fafc', fontWeight: 700 } }}
                />
            </Paper>

            <Dialog open={!!selectedLog} onClose={() => setSelectedLog(null)} maxWidth="md" fullWidth>
                <DialogTitle sx={{ fontWeight: 700 }}>State Changes (Diff)</DialogTitle>
                <DialogContent dividers>
                    {renderDiffTable()}
                </DialogContent>
            </Dialog>
        </Box>
    );
}
