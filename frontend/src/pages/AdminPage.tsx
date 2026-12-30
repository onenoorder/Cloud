import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import CircularProgress from '@mui/material/CircularProgress';
import Typography from '@mui/material/Typography';
import { AdminBar } from '../components/AdminBar';
import { ChangePasswordForm } from '../components/ChangePasswordForm';
import { DeleteUserDialog } from '../components/DeleteUserDialog';
import { QuotaDialog } from '../components/QuotaDialog';
import { UserTable } from '../components/UserTable';
import { errorMessageOf } from '../errors/ErrorMessageResolver';
import { useAdminPage } from '../hooks/useAdminPage';
import { useAuth } from '../hooks/useAuth';

function UsersSection({ page }: { readonly page: ReturnType<typeof useAdminPage> }) {
  const { data, error } = page.users;
  const failure = error === null ? null : <Alert severity="error">{errorMessageOf(error)}</Alert>;
  const table = data === undefined ? <CircularProgress aria-label="Loading users" /> : <UserTable users={data} onToggleAccess={page.toggle} onEditQuota={page.setQuotaTarget} onDelete={page.setTarget} />;
  return (
    <>
      {failure}
      {table}
    </>
  );
}

export function AdminPage() {
  const page = useAdminPage();
  const { changePassword } = useAuth();
  const dialog = page.target === null ? null : <DeleteUserDialog user={page.target} onConfirm={page.remove} onClose={page.clearTarget} />;
  const quotaDialog = page.quotaTarget === null ? null : <QuotaDialog user={page.quotaTarget} onSubmit={page.saveQuota} onClose={page.clearQuotaTarget} />;
  return (
    <Box sx={{ minHeight: '100vh', bgcolor: 'background.default' }}>
      <AdminBar />
      <Box component="main" sx={{ p: { xs: 1, sm: 3 }, display: 'grid', gap: 2 }}>
        <Typography variant="h5" component="h1" color="primary">
          Users
        </Typography>
        <UsersSection page={page} />
        <Box sx={{ maxWidth: 480 }}>
          <ChangePasswordForm change={changePassword} />
        </Box>
      </Box>
      {dialog}
      {quotaDialog}
    </Box>
  );
}
