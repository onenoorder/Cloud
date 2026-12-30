import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Paper from '@mui/material/Paper';
import Typography from '@mui/material/Typography';
import { ChangePasswordForm } from '../components/ChangePasswordForm';
import { useAuth } from '../hooks/useAuth';
import { useForcedPasswordChange } from '../hooks/useForcedPasswordChange';

export function ChangePasswordPage() {
  const { logout } = useAuth();
  const change = useForcedPasswordChange();
  return (
    <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', p: 2, background: (t) => t.palette.gradient.auth }}>
      <Paper sx={{ p: 3, width: '100%', maxWidth: 480, display: 'grid', gap: 2 }}>
        <Typography variant="h5" component="h1" color="primary">
          Choose a new password
        </Typography>
        <Alert severity="warning">You must change your password before you can continue.</Alert>
        <ChangePasswordForm change={change} />
        <Button variant="outlined" onClick={() => void logout()}>
          Sign out
        </Button>
      </Paper>
    </Box>
  );
}
