import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Paper from '@mui/material/Paper';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { MIN_PASSWORD_LENGTH, PasswordPolicy } from '../api/PasswordPolicy';
import { useAuth } from '../hooks/useAuth';
import { useChangePasswordForm } from '../hooks/useChangePasswordForm';

const policy = new PasswordPolicy();

export function SettingsPage() {
  const { logout, changePassword } = useAuth();
  const form = useChangePasswordForm(changePassword, policy);
  return (
    <Paper variant="outlined" sx={{ p: 3, maxWidth: 480, display: 'grid', gap: 2 }}>
      <Typography variant="h5" component="h1" color="primary">
        Settings
      </Typography>
      <Paper component="form" variant="outlined" onSubmit={form.onSubmit} sx={{ p: 2, display: 'grid', gap: 2 }}>
        <Typography variant="h6" component="h2">
          Change password
        </Typography>
        {form.error === null ? null : <Alert severity="error">{form.error}</Alert>}
        <TextField label="Current password" type="password" autoComplete="current-password" required value={form.current} onChange={(e) => form.setCurrent(e.target.value)} />
        <TextField label="New password" type="password" autoComplete="new-password" required helperText={`At least ${MIN_PASSWORD_LENGTH} characters`} value={form.next} onChange={(e) => form.setNext(e.target.value)} />
        <Button type="submit" variant="contained" disabled={form.pending}>
          Change password
        </Button>
      </Paper>
      <Button variant="outlined" onClick={() => void logout()}>
        Sign out
      </Button>
    </Paper>
  );
}
