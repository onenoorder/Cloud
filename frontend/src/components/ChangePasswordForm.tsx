import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Paper from '@mui/material/Paper';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { MIN_PASSWORD_LENGTH, PasswordPolicy } from '../api/PasswordPolicy';
import { useChangePasswordForm } from '../hooks/useChangePasswordForm';

const policy = new PasswordPolicy();

export interface ChangePasswordFormProps {
  readonly change: (currentPassword: string, newPassword: string) => Promise<void>;
}

export function ChangePasswordForm({ change }: ChangePasswordFormProps) {
  const form = useChangePasswordForm(change, policy);
  return (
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
  );
}
