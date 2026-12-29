import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Link from '@mui/material/Link';
import Paper from '@mui/material/Paper';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';
import { Link as RouterLink } from 'react-router-dom';
import { MIN_PASSWORD_LENGTH } from '../api/PasswordPolicy';
import { useAuthForm } from '../hooks/useAuthForm';
import type { CredentialsSubmit } from '../hooks/useAuthForm';

export interface AuthFormProps {
  readonly title: string;
  readonly submitLabel: string;
  readonly submit: CredentialsSubmit;
  readonly alternateLabel: string;
  readonly alternatePath: string;
  readonly showPasswordHint?: boolean;
}

export function AuthForm({ title, submitLabel, submit, alternateLabel, alternatePath, showPasswordHint = false }: AuthFormProps) {
  const form = useAuthForm(submit);
  const hint = showPasswordHint ? `At least ${MIN_PASSWORD_LENGTH} characters` : undefined;
  return (
    <Box sx={{ minHeight: '100vh', display: 'grid', placeItems: 'center', p: 2, background: (t) => t.palette.gradient.auth }}>
      <Paper component="form" onSubmit={form.onSubmit} sx={{ p: 3, width: '100%', maxWidth: 400, display: 'grid', gap: 2 }}>
        <Typography variant="h5" component="h1" color="primary">
          {title}
        </Typography>
        {form.error === null ? null : <Alert severity="error">{form.error}</Alert>}
        <TextField label="Username" autoComplete="username" required value={form.userName} onChange={(e) => form.setUserName(e.target.value)} />
        <TextField
          label="Password"
          type="password"
          autoComplete={showPasswordHint ? 'new-password' : 'current-password'}
          required
          helperText={hint}
          slotProps={{ htmlInput: { minLength: showPasswordHint ? MIN_PASSWORD_LENGTH : undefined } }}
          value={form.password}
          onChange={(e) => form.setPassword(e.target.value)}
        />
        <Button type="submit" variant="contained" size="large" disabled={form.pending}>
          {submitLabel}
        </Button>
        <Link component={RouterLink} to={alternatePath} textAlign="center">
          {alternateLabel}
        </Link>
      </Paper>
    </Box>
  );
}
