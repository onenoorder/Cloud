import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import CircularProgress from '@mui/material/CircularProgress';
import type { ReactNode } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router-dom';
import type { AccessDecision } from '../api/AccessPolicy';
import { useAccessDecision } from '../hooks/useAccessDecision';
import { ChangePasswordPage } from '../pages/ChangePasswordPage';
import { RemoteAdminNotice } from './RemoteAdminNotice';

const centered = (content: ReactNode) => <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', p: 2 }}>{content}</Box>;

export function AccountGate() {
  const decision = useAccessDecision(useLocation().pathname);
  const views: Record<AccessDecision, ReactNode> = {
    loading: centered(<CircularProgress aria-label="Loading account" />),
    error: centered(<Alert severity="error">Your account could not be loaded.</Alert>),
    'change-password': <ChangePasswordPage />,
    'go-admin': <Navigate to="/admin" replace />,
    'go-home': <Navigate to="/" replace />,
    'remote-admin': <RemoteAdminNotice />,
    allow: <Outlet />,
  };
  return views[decision];
}
