import { createTheme } from "@mui/material";

export const theme = createTheme({
  palette: {
    background: { default: "#F3F4F6" }, // Light Gray Background
    primary: { main: "#0a2540" },       // Navy
    secondary: { main: "#4FD1C5" },     // Teal
    text: { primary: "#0f172a", secondary: "#64748b" },
  },
  typography: {
    fontFamily: '"Segoe UI", "Roboto", "Helvetica", "Arial", sans-serif',
    h1: { fontWeight: 700 },
    h2: { fontWeight: 600 },
    h3: { fontWeight: 600 },
    h4: { fontWeight: 600 },
    button: { textTransform: "none", fontWeight: 600 },
  },
  components: {
    MuiCard: {
      styleOverrides: {
        root: { borderRadius: 8, boxShadow: "0 1px 3px rgba(0,0,0,0.1)" },
      },
    },
    MuiButton: {
      styleOverrides: {
        root: { borderRadius: 8 },
      },
    },
  },
});