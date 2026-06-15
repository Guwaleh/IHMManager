import React from 'react';
import ReactDOM from 'react-dom/client';
import App from './App.tsx';
import { ThemeProvider, CssBaseline } from '@mui/material';
import { theme } from './config/theme';
import { AuthProvider } from "react-oidc-context";
import { zitadelConfig } from './config/zitadel';
import { CompanyProvider } from './context/CompanyContext';

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <AuthProvider {...zitadelConfig}>
      <CompanyProvider>
        <ThemeProvider theme={theme}>
          <CssBaseline />
          <App />
        </ThemeProvider>
      </CompanyProvider>
    </AuthProvider>
  </React.StrictMode>,
);