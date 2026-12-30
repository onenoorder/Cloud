import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import { useAuth } from '../hooks/useAuth';

export function RemoteAdminNotice() {
  const { logout } = useAuth();
  return (
    <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', p: 2, gap: 2 }}>
      <Alert severity="warning" action={<Button color="inherit" onClick={() => void logout()}>Sign out</Button>}>
        The administration console is only available on localhost.
      </Alert>
    </Box>
  );
}
