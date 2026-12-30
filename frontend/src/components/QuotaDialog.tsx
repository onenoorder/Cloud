import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogContentText from '@mui/material/DialogContentText';
import DialogTitle from '@mui/material/DialogTitle';
import TextField from '@mui/material/TextField';
import { useState } from 'react';
import type { FormEvent } from 'react';
import { QuotaConverter } from '../api/QuotaConverter';
import type { UserSummaryModel } from '../api/models';

const converter = new QuotaConverter();

export interface QuotaDialogProps {
  readonly user: UserSummaryModel;
  readonly pending?: boolean;
  readonly onSubmit: (user: UserSummaryModel, quotaBytes: number) => void;
  readonly onClose: () => void;
}

export function QuotaDialog({ user, pending = false, onSubmit, onClose }: QuotaDialogProps) {
  const [value, setValue] = useState(converter.toGigabytes(user.quotaBytes));
  const bytes = converter.toBytes(value);
  const submit = (event: FormEvent) => {
    event.preventDefault();
    return bytes === null ? undefined : onSubmit(user, bytes);
  };
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="xs" component="form" onSubmit={submit}>
      <DialogTitle>Storage limit of {user.userName}</DialogTitle>
      <DialogContent>
        <DialogContentText>Existing files are kept when the limit is lowered.</DialogContentText>
        <TextField autoFocus fullWidth margin="dense" label="Limit in GB" value={value} onChange={(e) => setValue(e.target.value)} error={bytes === null} helperText={bytes === null ? 'Enter a number of 0 or more.' : ' '} slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button type="submit" variant="contained" disabled={bytes === null || pending}>
          Save limit
        </Button>
      </DialogActions>
    </Dialog>
  );
}
