import { useEffect, useState } from "react";
import {
  Box, Typography, Paper, Grid, Divider,
  CircularProgress, Alert, LinearProgress, Chip,
} from "@mui/material";
import {
  Ship, Package, FlaskConical, ShieldCheck,
  ShieldAlert, FileWarning, TriangleAlert,
} from "lucide-react";
import { useAuth } from "react-oidc-context";
import { useCompany } from "../context/CompanyContext";
import DashboardService, { type DashboardData } from "../services/DashboardService";
import { MATERIAL_OPTIONS } from "../data/materialOptions";

// ── Helpers ────────────────────────────────────────────────────────────────

function getMaterialLabel(value: string): string {
  return MATERIAL_OPTIONS.find((o) => o.value === value)?.label ?? value;
}

// ── Sub-components ─────────────────────────────────────────────────────────

interface StatCardProps {
  icon: React.ReactNode;
  label: string;
  value: number;
}

function StatCard({ icon, label, value }: StatCardProps) {
  return (
    <Paper elevation={0} sx={{ p: 3, border: "1px solid #e2e8f0", borderRadius: 2, height: "100%" }}>
      <Box sx={{ display: "flex", alignItems: "center", gap: 1.5, mb: 1.5 }}>
        <Box sx={{ color: "#0f172a", display: "flex" }}>{icon}</Box>
        <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 500 }}>
          {label}
        </Typography>
      </Box>
      <Typography variant="h3" sx={{ fontWeight: 700, color: "#0f172a" }}>
        {value}
      </Typography>
    </Paper>
  );
}

interface ComplianceRowProps {
  icon: React.ReactNode;
  label: string;
  value: number;
  severity: "ok" | "warn" | "error";
  description: string;
}

function ComplianceRow({ icon, label, value, severity, description }: ComplianceRowProps) {
  const colors = {
    ok:    { bg: "#f0fdf4", border: "#bbf7d0", text: "#166534", chip: "success" as const },
    warn:  { bg: "#fffbeb", border: "#fde68a", text: "#92400e", chip: "warning" as const },
    error: { bg: "#fef2f2", border: "#fecaca", text: "#991b1b", chip: "error"   as const },
  };
  const c = colors[severity];

  return (
    <Paper
      elevation={0}
      sx={{
        p: 2.5, border: `1px solid ${c.border}`, borderRadius: 2, bgcolor: c.bg,
        display: "flex", alignItems: "center", gap: 2,
      }}
    >
      <Box sx={{ color: c.text, display: "flex", flexShrink: 0 }}>{icon}</Box>
      <Box sx={{ flex: 1, minWidth: 0 }}>
        <Typography variant="body2" sx={{ fontWeight: 600, color: c.text }}>
          {label}
        </Typography>
        <Typography variant="caption" color="text.secondary">
          {description}
        </Typography>
      </Box>
      <Chip
        label={value}
        size="small"
        color={c.chip}
        sx={{ fontWeight: 700, minWidth: 40 }}
      />
    </Paper>
  );
}

// ── Main page ──────────────────────────────────────────────────────────────

export default function Dashboard() {
  const auth = useAuth();
  const { selectedCompanyId, availableCompanies, isLoading: companyLoading } = useCompany();

  const [data, setData] = useState<DashboardData | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!selectedCompanyId || !auth.user?.access_token) return;
    setLoading(true);
    setError(null);
    DashboardService.get(selectedCompanyId, auth.user.access_token)
      .then(setData)
      .catch(() => setError("Failed to load dashboard. Please try again."))
      .finally(() => setLoading(false));
  }, [selectedCompanyId, auth.user?.access_token]);

  const companyName = availableCompanies.find((c) => c.id === selectedCompanyId)?.name;
  const maxMaterialCount = data?.topMaterials[0]?.count ?? 1;

  if (companyLoading || loading) {
    return (
      <Box sx={{ display: "flex", justifyContent: "center", mt: 10 }}>
        <CircularProgress sx={{ color: "#0f172a" }} />
      </Box>
    );
  }

  if (!selectedCompanyId) {
    return (
      <Box sx={{ mt: 4 }}>
        <Alert severity="info">Login and select a company to view the dashboard.</Alert>
      </Box>
    );
  }

  if (error) {
    return <Box sx={{ mt: 4 }}><Alert severity="error">{error}</Alert></Box>;
  }

  return (
    <Box sx={{ maxWidth: 1100, pb: 8 }}>
      {/* Header */}
      <Box sx={{ mb: 4 }}>
        <Typography variant="h4" sx={{ fontWeight: 700, color: "#0f172a" }}>
          IHM Compliance Dashboard
        </Typography>
        {companyName && (
          <Typography variant="body1" color="text.secondary" sx={{ mt: 0.5 }}>
            {companyName}
          </Typography>
        )}
      </Box>

      {data && (
        <>
          {/* Fleet overview */}
          <Typography variant="h6" sx={{ fontWeight: 600, mb: 2, color: "#0f172a" }}>
            Fleet Overview
          </Typography>
          <Grid container spacing={2} sx={{ mb: 4 }}>
            <Grid size={{ xs: 12, sm: 4 }}>
              <StatCard icon={<Ship size={22} />} label="Total Vessels" value={data.totalVessels} />
            </Grid>
            <Grid size={{ xs: 12, sm: 4 }}>
              <StatCard icon={<Package size={22} />} label="Total Components" value={data.totalComponents} />
            </Grid>
            <Grid size={{ xs: 12, sm: 4 }}>
              <StatCard icon={<FlaskConical size={22} />} label="Hazmat Declarations" value={data.totalHazmatDeclarations} />
            </Grid>
          </Grid>

          <Divider sx={{ mb: 4 }} />

          {/* Compliance health */}
          <Typography variant="h6" sx={{ fontWeight: 600, mb: 2, color: "#0f172a" }}>
            Compliance Health
          </Typography>
          <Grid container spacing={2} sx={{ mb: 4 }}>
            <Grid size={{ xs: 12, sm: 6 }}>
              <ComplianceRow
                icon={<ShieldCheck size={22} />}
                label="Vessels with IHM started"
                value={data.vesselsWithIhm}
                severity="ok"
                description="Vessels with at least one component registered"
              />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <ComplianceRow
                icon={<ShieldAlert size={22} />}
                label="Vessels without IHM"
                value={data.vesselsWithoutIhm}
                severity={data.vesselsWithoutIhm === 0 ? "ok" : "error"}
                description="Vessels with zero components — non-compliant"
              />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <ComplianceRow
                icon={<FileWarning size={22} />}
                label="Components missing SDoC"
                value={data.componentsMissingSdoc}
                severity={data.componentsMissingSdoc === 0 ? "ok" : "warn"}
                description="Supplier's Declaration of Conformity not uploaded"
              />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <ComplianceRow
                icon={<FileWarning size={22} />}
                label="Components missing MD"
                value={data.componentsMissingMd}
                severity={data.componentsMissingMd === 0 ? "ok" : "warn"}
                description="Material Declaration not uploaded (hazmat declared)"
              />
            </Grid>
            <Grid size={{ xs: 12, sm: 6 }}>
              <ComplianceRow
                icon={<TriangleAlert size={22} />}
                label="Threshold violations"
                value={data.componentsWithThresholdViolations}
                severity={data.componentsWithThresholdViolations === 0 ? "ok" : "error"}
                description="Components with materials exceeding EU SRR / HKC limits"
              />
            </Grid>
          </Grid>

          <Divider sx={{ mb: 4 }} />

          {/* Top materials */}
          <Typography variant="h6" sx={{ fontWeight: 600, mb: 2, color: "#0f172a" }}>
            Most Frequent Hazardous Materials
          </Typography>

          {data.topMaterials.length === 0 ? (
            <Typography variant="body2" color="text.secondary">
              No hazardous materials declared yet.
            </Typography>
          ) : (
            <Paper elevation={0} sx={{ border: "1px solid #e2e8f0", borderRadius: 2, overflow: "hidden" }}>
              {data.topMaterials.map((m, i) => {
                const option = MATERIAL_OPTIONS.find((o) => o.value === m.materialName);
                const pct = (m.count / maxMaterialCount) * 100;
                const isAnnexI = option?.annex === "Annex I";
                return (
                  <Box key={m.materialName}>
                    {i > 0 && <Divider />}
                    <Box sx={{ px: 3, py: 2 }}>
                      <Box sx={{ display: "flex", justifyContent: "space-between", alignItems: "center", mb: 1 }}>
                        <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
                          <Typography variant="body2" sx={{ fontWeight: 600 }}>
                            {getMaterialLabel(m.materialName)}
                          </Typography>
                          <Chip
                            label={option?.annex ?? "Unknown"}
                            size="small"
                            sx={{
                              height: 20, fontSize: "0.65rem",
                              bgcolor: isAnnexI ? "#fef2f2" : "#fefce8",
                              color:   isAnnexI ? "#991b1b" : "#854d0e",
                              border:  `1px solid ${isAnnexI ? "#fecaca" : "#fde68a"}`,
                            }}
                          />
                        </Box>
                        <Typography variant="body2" sx={{ fontWeight: 700, color: "#64748b", ml: 2 }}>
                          {m.count} {m.count === 1 ? "component" : "components"}
                        </Typography>
                      </Box>
                      <LinearProgress
                        variant="determinate"
                        value={pct}
                        sx={{
                          height: 6, borderRadius: 3, bgcolor: "#f1f5f9",
                          "& .MuiLinearProgress-bar": {
                            bgcolor: isAnnexI ? "#ef4444" : "#f59e0b",
                            borderRadius: 3,
                          },
                        }}
                      />
                    </Box>
                  </Box>
                );
              })}
            </Paper>
          )}
        </>
      )}
    </Box>
  );
}
