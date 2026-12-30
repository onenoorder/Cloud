import Button from '@mui/material/Button';
import Paper from '@mui/material/Paper';
import Typography from '@mui/material/Typography';
import { ChangePasswordForm } from '../components/ChangePasswordForm';
import { useAuth } from '../hooks/useAuth';

export function SettingsPage() {
  const { logout, changePassword } = useAuth();
  return (
    <Paper variant="outlined" sx={{ p: 3, maxWidth: 480, display: 'grid', gap: 2 }}>
      <Typography variant="h5" component="h1" color="primary">
        Settings
      </Typography>
      <ChangePasswordForm change={changePassword} />
      <Button variant="outlined" onClick={() => void logout()}>
        Sign out
      </Button>
    </Paper>
  );
}
