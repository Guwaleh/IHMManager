import { useState, useEffect } from "react";
import {
    Box, Typography, Paper, Table, TableBody, TableCell, TableContainer,
    TableHead, TableRow, Switch, CircularProgress, Alert, Select, MenuItem,
    FormControl,
} from "@mui/material";
import { useAuth } from "react-oidc-context";
import { useCompany } from "../context/CompanyContext";

type CompanyRole = "Spectator" | "Manager" | "Admin";
type AccessValue = CompanyRole | "none";

interface AssignedCompany {
    companyId: number;
    role: CompanyRole;
}

interface UserEntry {
    id: number;
    zitadelId: string;
    name: string;
    isAdmin: boolean;
    assignedCompanies: AssignedCompany[];
}

export default function AdminUsersPage() {
    const auth = useAuth();
    const { isAdmin, refreshCompanies } = useCompany();
    const [users, setUsers] = useState<UserEntry[]>([]);
    const [allSystemCompanies, setAllSystemCompanies] = useState<any[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);

    useEffect(() => {
        if (isAdmin && auth.user?.access_token) {
            loadUsers();
        } else {
            setLoading(false);
        }
    }, [isAdmin, auth.user?.access_token]);

    const loadUsers = async () => {
        try {
            const [resUsers, resCompanies] = await Promise.all([
                fetch("/api/AdminUser/GetAll", {
                    headers: { "Authorization": `Bearer ${auth.user?.access_token}` }
                }),
                fetch("/api/Company/GetAllForAdmin", {
                    headers: { "Authorization": `Bearer ${auth.user?.access_token}` }
                }),
            ]);
            if (!resUsers.ok) throw new Error("Failed to load users");
            if (!resCompanies.ok) throw new Error("Failed to load companies");
            setUsers(await resUsers.json());
            setAllSystemCompanies(await resCompanies.json());
        } catch (err) {
            setError("Could not load users. Make sure you have admin privileges.");
            console.error(err);
        } finally {
            setLoading(false);
        }
    };

    const toggleAdminStatus = async (userId: number, currentStatus: boolean) => {
        try {
            const res = await fetch(`/api/AdminUser/${userId}/toggle-admin`, {
                method: "PUT",
                headers: { "Authorization": `Bearer ${auth.user?.access_token}` }
            });
            if (res.ok) {
                setUsers(users.map(u => u.id === userId ? { ...u, isAdmin: !currentStatus } : u));
            } else {
                alert(`Failed to change role: ${await res.text()}`);
            }
        } catch (err) {
            console.error("Failed to toggle admin status", err);
        }
    };

    // Single handler for the company dropdown: "none" revokes access, any role assigns/updates
    const handleCompanyAccess = async (userId: number, companyId: number, value: AccessValue, currentlyAssigned: boolean) => {
        if (value === "none") {
            // Revoke access
            const res = await fetch(`/api/AdminUser/${userId}/remove-company/${companyId}`, {
                method: "DELETE",
                headers: { "Authorization": `Bearer ${auth.user?.access_token}` }
            });
            if (res.ok) {
                setUsers(users.map(u => u.id !== userId ? u : {
                    ...u, assignedCompanies: u.assignedCompanies.filter(c => c.companyId !== companyId)
                }));
                await refreshCompanies();
            }
        } else {
            // Grant access (if not already) then set role
            if (!currentlyAssigned) {
                const assignRes = await fetch(`/api/AdminUser/${userId}/assign-company/${companyId}`, {
                    method: "POST",
                    headers: { "Authorization": `Bearer ${auth.user?.access_token}` }
                });
                if (!assignRes.ok) { alert("Failed to grant access"); return; }
            }
            if (value !== "Spectator" || currentlyAssigned) {
                // Only call role endpoint if changing from default or switching between roles
                const roleRes = await fetch(`/api/AdminUser/${userId}/company/${companyId}/role`, {
                    method: "PUT",
                    headers: {
                        "Authorization": `Bearer ${auth.user?.access_token}`,
                        "Content-Type": "application/json",
                    },
                    body: JSON.stringify(value),
                });
                if (!roleRes.ok) { alert(`Failed to set role: ${await roleRes.text()}`); return; }
            }
            setUsers(users.map(u => {
                if (u.id !== userId) return u;
                const exists = u.assignedCompanies.find(c => c.companyId === companyId);
                const newRole = value as CompanyRole;
                return {
                    ...u,
                    assignedCompanies: exists
                        ? u.assignedCompanies.map(c => c.companyId === companyId ? { ...c, role: newRole } : c)
                        : [...u.assignedCompanies, { companyId, role: newRole }],
                };
            }));
            await refreshCompanies();
        }
    };

    if (!isAdmin) return <Box sx={{ p: 4 }}><Alert severity="error">Access Denied. Admins only.</Alert></Box>;
    if (loading) return <Box sx={{ p: 4, display: "flex", justifyContent: "center" }}><CircularProgress /></Box>;

    return (
        <Box sx={{ p: 4, maxWidth: 1200, mx: "auto" }}>
            <Typography variant="h4" sx={{ mb: 4, fontWeight: "bold", color: "#0f172a" }}>
                User Administration
            </Typography>

            {error && <Alert severity="error" sx={{ mb: 3 }}>{error}</Alert>}

            <TableContainer component={Paper} sx={{ borderRadius: 2, boxShadow: "0 4px 6px -1px rgb(0 0 0 / 0.1)" }}>
                <Table>
                    <TableHead sx={{ bgcolor: "#f8fafc" }}>
                        <TableRow>
                            <TableCell sx={{ fontWeight: 600 }}>User</TableCell>
                            <TableCell sx={{ fontWeight: 600 }}>System Role</TableCell>
                            <TableCell sx={{ fontWeight: 600 }}>Company Access &amp; Role</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {users.map(user => (
                            <TableRow key={user.id} hover>
                                {/* User name */}
                                <TableCell>{user.name || user.zitadelId}</TableCell>

                                {/* System-level admin toggle */}
                                <TableCell>
                                    <Box sx={{ display: "flex", alignItems: "center", gap: 1.5 }}>
                                        <Box sx={{
                                            display: "inline-block",
                                            px: 1.5, py: 0.5, borderRadius: 1,
                                            fontSize: "0.8rem", fontWeight: 600,
                                            bgcolor: user.isAdmin ? "#fee2e2" : "#e0f2fe",
                                            color: user.isAdmin ? "#991b1b" : "#075985",
                                            minWidth: 100, textAlign: "center",
                                        }}>
                                            {user.isAdmin ? "System Admin" : "Standard User"}
                                        </Box>
                                        <Switch
                                            size="small"
                                            checked={user.isAdmin}
                                            onChange={() => toggleAdminStatus(user.id, user.isAdmin)}
                                            color="error"
                                        />
                                    </Box>
                                </TableCell>

                                {/* Per-company access via a single dropdown per company */}
                                <TableCell>
                                    <Box sx={{ display: "flex", gap: 1.5, flexWrap: "wrap", alignItems: "center" }}>
                                        {allSystemCompanies.map(company => {
                                            const assignment = user.assignedCompanies.find(c => c.companyId === company.id);
                                            const currentValue: AccessValue = assignment?.role ?? "none";

                                            return (
                                                <Box key={company.id} sx={{ display: "flex", alignItems: "center", gap: 1 }}>
                                                    <Typography variant="body2" sx={{ fontWeight: 500, color: "#334155" }}>
                                                        {company.name}
                                                    </Typography>
                                                    <FormControl size="small">
                                                        <Select
                                                            value={currentValue}
                                                            onChange={(e) => handleCompanyAccess(
                                                                user.id, company.id,
                                                                e.target.value as AccessValue,
                                                                !!assignment
                                                            )}
                                                            sx={{
                                                                minWidth: 150,
                                                                fontSize: "0.8rem",
                                                                bgcolor: currentValue === "none" ? "#f8fafc" : currentValue === "Manager" ? "#e0f2fe" : "#f1f5f9",
                                                                color: currentValue === "Manager" ? "#075985" : "#475569",
                                                                fontWeight: 600,
                                                                "& .MuiOutlinedInput-notchedOutline": {
                                                                    borderColor: currentValue === "none" ? "#e2e8f0" : currentValue === "Manager" ? "#bae6fd" : "#cbd5e1",
                                                                },
                                                            }}
                                                        >
                                                            <MenuItem value="none" sx={{ color: "#94a3b8", fontStyle: "italic" }}>No access</MenuItem>
                                                            <MenuItem value="Spectator">Spectator</MenuItem>
                                                            <MenuItem value="Manager">Editor</MenuItem>
                                                        </Select>
                                                    </FormControl>
                                                </Box>
                                            );
                                        })}
                                    </Box>
                                </TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
        </Box>
    );
}
