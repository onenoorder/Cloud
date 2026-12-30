import DeleteIcon from '@mui/icons-material/Delete';
import EditIcon from '@mui/icons-material/Edit';
import IconButton from '@mui/material/IconButton';
import Paper from '@mui/material/Paper';
import Switch from '@mui/material/Switch';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import type { UserSummaryModel } from '../api/models';
import { ItemFormatter } from './ItemFormatter';

const formatter = new ItemFormatter();

export interface UserTableProps {
  readonly users: readonly UserSummaryModel[];
  readonly onToggleAccess: (user: UserSummaryModel, approved: boolean) => void;
  readonly onEditQuota: (user: UserSummaryModel) => void;
  readonly onDelete: (user: UserSummaryModel) => void;
}

function UserRow({ user, onToggleAccess, onEditQuota, onDelete }: Omit<UserTableProps, 'users'> & { readonly user: UserSummaryModel }) {
  return (
    <TableRow>
      <TableCell component="th" scope="row">{user.userName}</TableCell>
      <TableCell>{formatter.date(user.createdAt)}</TableCell>
      <TableCell>
        {`${formatter.size(user.usedBytes)} / ${formatter.size(user.quotaBytes)}`}
        <IconButton size="small" aria-label={`Change limit of ${user.userName}`} onClick={() => onEditQuota(user)}>
          <EditIcon fontSize="small" />
        </IconButton>
      </TableCell>
      <TableCell>
        <Switch checked={user.storageApproved} onChange={(_, approved) => onToggleAccess(user, approved)} slotProps={{ input: { 'aria-label': `Storage access for ${user.userName}` } }} />
      </TableCell>
      <TableCell align="right">
        <IconButton aria-label={`Delete ${user.userName}`} onClick={() => onDelete(user)}>
          <DeleteIcon />
        </IconButton>
      </TableCell>
    </TableRow>
  );
}

export function UserTable({ users, onToggleAccess, onEditQuota, onDelete }: UserTableProps) {
  const rows = users.map((user) => <UserRow key={user.id} user={user} onToggleAccess={onToggleAccess} onEditQuota={onEditQuota} onDelete={onDelete} />);
  return (
    <TableContainer component={Paper} variant="outlined">
      <Table aria-label="Users">
        <TableHead>
          <TableRow>
            <TableCell>Name</TableCell>
            <TableCell>Created</TableCell>
            <TableCell>Used / quota</TableCell>
            <TableCell>Storage access</TableCell>
            <TableCell align="right">Delete</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>{rows}</TableBody>
      </Table>
    </TableContainer>
  );
}
