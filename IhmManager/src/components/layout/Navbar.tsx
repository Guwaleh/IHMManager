import { useState } from "react";
import { NavLink, useLocation } from "react-router-dom";
import { Menu } from "lucide-react";
import {
  AppBar, Toolbar, Box, Button, Container, Chip, IconButton,
} from "@mui/material";
import { useAuth } from "react-oidc-context";
import { useCompany } from "../../context/CompanyContext";
import { navItems } from "./navConfig";
import { NavMobileDrawer } from "./NavMobileDrawer";
import { CompanySelector } from "./CompanySelector";
import AddCompanyDialog from "./AddCompanyDialog";
import DeleteCompanyDialog from "./DeleteCompanyDialog";
import Logo from "../../assets/calmocean-logo-.png";

export default function Navbar() {
  const location = useLocation();
  const auth = useAuth();
  const { isAdmin, canWrite, selectedCompanyId, setSelectedCompanyId, availableCompanies } = useCompany();
  
  const [mobileOpen, setMobileOpen] = useState(false);
  const [isCompanyDialogOpen, setIsCompanyDialogOpen] = useState(false);
  const [companyToDelete, setCompanyToDelete] = useState<{id: number, name: string} | null>(null);

  return (
    <>
      <AppBar
        position="sticky"
        elevation={0}
        sx={{
          backgroundColor: "#1b305c",
          backdropFilter: "blur(12px)",
          borderBottom: "1px solid rgba(255, 255, 255, 0.08)",
          color: "white",
        }}
      >
        <Container maxWidth="xl">
          <Toolbar disableGutters sx={{ height: 72, justifyContent: "space-between" }}>

            {/* Left: Logo + mobile menu button */}
            <Box sx={{ display: "flex", alignItems: "center" }}>
              <IconButton
                color="inherit"
                aria-label="open drawer"
                edge="start"
                onClick={() => setMobileOpen(true)}
                sx={{ mr: 2, display: { md: "none" } }}
              >
                <Menu />
              </IconButton>
              <Box
                component={NavLink}
                to="/"
                sx={{ display: "flex", alignItems: "center", "&:hover": { opacity: 0.9 } }}
              >
                <img 
                  src={Logo} 
                  alt="CalmOcean" 
                  width="176" 
                  height="40" 
                  style={{ height: "40px", width: "auto", display: "block" }} 
                />
              </Box>
            </Box>

            {/* Middle: Desktop nav links */}
            <Box sx={{ display: { xs: "none", md: "flex" }, gap: 0.5, alignItems: "center" }}>
              {navItems.filter(item => item.href !== "/insights" || canWrite).map((item) => {
                const isActive = location.pathname === item.href;
                return (
                  <Button
                    key={item.href}
                    component={NavLink}
                    to={item.href}
                    disableRipple
                    sx={{
                      position: "relative",
                      color: isActive ? "#22d3ee" : "#ffffff",
                      fontWeight: isActive ? 600 : 500,
                      fontSize: "0.85rem",
                      textTransform: "capitalize",
                      px: 1.5, py: 1,
                      minWidth: "auto",
                      "&:hover": { color: "#e2e8f0", bgcolor: "rgba(255,255,255,0.03)" },
                      "&::after": isActive ? {
                        content: '""', position: "absolute", bottom: 6, left: 12, right: 12,
                        height: "2px", background: "#22d3ee", borderRadius: "2px", boxShadow: "0 0 8px #22d3ee",
                      } : {},
                    }}
                  >
                    {item.label}
                  </Button>
                );
              })}
            </Box>

            {/* Right: Company selector + role badge + auth */}
            <Box sx={{ display: "flex", gap: 1.5, alignItems: "center" }}>
              {auth.isAuthenticated && auth.user ? (
                <>
                  <CompanySelector
                    selectedCompanyId={selectedCompanyId}
                    availableCompanies={availableCompanies}
                    isAdmin={isAdmin}
                    onChange={setSelectedCompanyId}
                    onCreateCompany={() => setIsCompanyDialogOpen(true)}
                    onDeleteCompany={(company) => setCompanyToDelete(company)}
                  />
                  <Chip
                    label={isAdmin ? "ADMIN" : "USER"}
                    size="small"
                    sx={{
                      bgcolor: isAdmin ? "rgba(239, 68, 68, 0.2)" : "rgba(34, 211, 238, 0.1)",
                      color: isAdmin ? "#f87171" : "#22d3ee",
                      fontWeight: 700, height: 24, fontSize: "0.7rem",
                      border: isAdmin ? "1px solid rgba(239, 68, 68, 0.3)" : "1px solid rgba(34, 211, 238, 0.3)",
                    }}
                  />
                  <Button
                    onClick={() => auth.signoutRedirect()}
                    variant="text"
                    size="small"
                    sx={{ color: "white", textTransform: "uppercase", minWidth: "auto", fontWeight: 600, "&:hover": { color: "#a5f3fc" } }}
                  >
                    Log Out
                  </Button>
                </>
              ) : (
                <Button
                  onClick={() => auth.signinRedirect()}
                  variant="outlined"
                  sx={{
                    color: "white", borderColor: "white", borderWidth: "1.5px", fontWeight: 700,
                    fontSize: "0.85rem", px: 3, py: 0.6, borderRadius: "6px", textTransform: "uppercase",
                    whiteSpace: "nowrap", letterSpacing: 0.5,
                    "&:hover": { borderColor: "white", bgcolor: "rgba(255,255,255,0.1)" },
                  }}
                >
                  Client Login
                </Button>
              )}
            </Box>

          </Toolbar>
        </Container>
      </AppBar>

      <NavMobileDrawer open={mobileOpen} onClose={() => setMobileOpen(false)} />
      <AddCompanyDialog open={isCompanyDialogOpen} onClose={() => setIsCompanyDialogOpen(false)} />
      <DeleteCompanyDialog 
        open={!!companyToDelete} 
        company={companyToDelete} 
        onClose={() => setCompanyToDelete(null)} 
      />
    </>
  );
}