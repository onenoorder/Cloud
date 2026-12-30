import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogContentText from '@mui/material/DialogContentText';
import DialogTitle from '@mui/material/DialogTitle';
import TextField from '@mui/material/TextField';
import { useState } from 'react';
import type { UserSummaryModel } from '../api/models';

export interface DeleteUserDialogProps {
  readonly user: UserSummaryModel;
  readonly onConfirm: (user: UserSummaryModel) => void;
  readonly onClose: () => void;
}

export function DeleteUserDialog({ user, onConfirm, onClose }: DeleteUserDialogProps) {
  const [typed, setTyped] = useState('');
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="xs">
      <DialogTitle>Delete {user.userName}</DialogTitle>
      <DialogContent>
        <DialogContentText>This removes the user and all of their files. This cannot be undone. Type the user name to confirm.</DialogContentText>
        <TextField autoFocus fullWidth margin="dense" label="Type the user name to confirm" value={typed} onChange={(e) => setTyped(e.target.value)} />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button color="error" variant="contained" disabled={typed !== user.userName} onClick={() => onConfirm(user)}>
          Delete user
        </Button>
      </DialogActions>
    </Dialog>
  );
}
