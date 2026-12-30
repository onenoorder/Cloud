import CircularProgress from '@mui/material/CircularProgress';
import Box from '@mui/material/Box';
import { Navigate } from 'react-router-dom';
import { useAuth } from '../hooks/useAuth';
import { AccountGate } from './AccountGate';

export function ProtectedRoute() {
  const { status } = useAuth();
  const views = {
    loading: (
      <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center' }}>
        <CircularProgress aria-label="Loading" />
      </Box>
    ),
    anonymous: <Navigate to="/login" replace />,
    authenticated: <AccountGate />,
  };
  return views[status];
}
