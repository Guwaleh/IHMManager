import { NavLink, useLocation } from "react-router-dom";
import {
  Box, Drawer, List, ListItem, ListItemButton, ListItemIcon, ListItemText,
} from "@mui/material";
import { navItems } from "./navConfig";
import Logo from "../../assets/calmocean-logo-.png";

interface NavMobileDrawerProps {
  open: boolean;
  onClose: () => void;
}

export function NavMobileDrawer({ open, onClose }: NavMobileDrawerProps) {
  const location = useLocation();

  return (
    <Drawer
      variant="temporary"
      open={open}
      onClose={onClose}
      ModalProps={{ keepMounted: true }}
      sx={{
        display: { xs: "block", md: "none" },
        "& .MuiDrawer-paper": { boxSizing: "border-box", width: 250, bgcolor: "#0f172a" },
      }}
    >
      <Box onClick={onClose} sx={{ textAlign: "center", height: "100%", bgcolor: "#0f172a", color: "white" }}>
        <Box sx={{ py: 3, display: "flex", justifyContent: "center", alignItems: "center" }}>
          {/* Explicit width/height prevent layout shift while the logo loads */}
          <img
            src={Logo}
            alt="CalmOcean"
            width="141"
            height="32"
            style={{ height: "32px", width: "auto" }}
          />
        </Box>
        <List>
          {navItems.map((item) => {
            const isActive = location.pathname === item.href;
            return (
              <ListItem key={item.href} disablePadding>
                <ListItemButton
                  component={NavLink}
                  to={item.href}
                  sx={{
                    textAlign: "left",
                    color: isActive ? "#22d3ee" : "#94a3b8",
                    bgcolor: isActive ? "rgba(34, 211, 238, 0.1)" : "transparent",
                    borderLeft: isActive ? "4px solid #22d3ee" : "4px solid transparent",
                    pl: 4,
                  }}
                >
                  <ListItemIcon sx={{ color: "inherit", minWidth: 40 }}>
                    <item.icon size={20} />
                  </ListItemIcon>
                  <ListItemText
                    primary={item.label}
                    primaryTypographyProps={{ fontWeight: isActive ? 700 : 500 }}
                  />
                </ListItemButton>
              </ListItem>
            );
          })}
        </List>
      </Box>
    </Drawer>
  );
}
