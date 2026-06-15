import { Suspense, lazy } from 'react';
import { BrowserRouter, Routes, Route } from 'react-router-dom';
import { Typography, Box, CircularProgress } from '@mui/material';
import Layout from './components/layout/Layout';

// Pages are lazy-loaded so each route's code is only downloaded when visited
const Dashboard = lazy(() => import('./pages/Dashboard'));
const VesselServices = lazy(() => import('./pages/VesselServices'));
const DocumentArchive = lazy(() => import('./pages/DocumentArchive'));
const VesselDetails = lazy(() => import('./pages/VesselDetails'));
const AddComponent = lazy(() => import('./pages/AddComponent'));
const AdminUsersPage = lazy(() => import('./pages/AdminUsersPage'));
const Insights = lazy(() => import('./pages/Insights'));

const Placeholder = ({ title }: { title: string }) => (
  <Box sx={{ p: 3 }}>
    <Typography variant="h4" sx={{ fontWeight: 'bold' }}>{title}</Typography>
    <Typography color="text.secondary">Under construction.</Typography>
  </Box>
);

// Spinner shown while a lazy-loaded page's code is downloading
const PageLoader = () => (
  <Box sx={{ display: 'flex', justifyContent: 'center', alignItems: 'center', height: '60vh' }}>
    <CircularProgress />
  </Box>
);

function App() {
  return (
    <BrowserRouter>
      <Suspense fallback={<PageLoader />}>
        <Routes>
          <Route path="/" element={<Layout />}>
            <Route index element={<Dashboard />} />

            <Route path="vessel-services" element={<VesselServices />} />
            <Route path="edit-component/:id" element={<AddComponent />} />
            <Route path="vessel-services/:imoNo/add-component" element={<AddComponent />} />
            <Route path="vessel-services/:imoNo" element={<VesselDetails />} />
            <Route path="vessel-services/:imoNo/document-archive" element={<DocumentArchive />} />
            <Route path="admin/users" element={<AdminUsersPage />} />

            {/* Placeholder routes for not-yet-implemented sections */}
            <Route path="company-services" element={<Placeholder title="Company Services" />} />
            <Route path="certificates" element={<Placeholder title="Certificates" />} />
            <Route path="date" element={<Placeholder title="DATE®" />} />
            <Route path="insights" element={<Insights />} />
            <Route path="orders" element={<Placeholder title="Orders" />} />
          </Route>
        </Routes>
      </Suspense>
    </BrowserRouter>
  );
}

export default App;