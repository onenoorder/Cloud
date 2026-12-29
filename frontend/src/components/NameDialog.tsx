import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import TextField from '@mui/material/TextField';
import { useState } from 'react';
import type { FormEvent } from 'react';
import { ItemNameValidator } from '../api/upload/ItemNameValidator';

const validator = new ItemNameValidator();

export interface NameDialogProps {
  readonly title: string;
  readonly confirmLabel: string;
  readonly initialValue?: string;
  readonly onSubmit: (name: string) => void;
  readonly onClose: () => void;
}

export function NameDialog({ title, confirmLabel, initialValue = '', onSubmit, onClose }: NameDialogProps) {
  const [name, setName] = useState(initialValue);
  const violation = validator.firstViolation(name);
  const submit = (event: FormEvent) => {
    event.preventDefault();
    onSubmit(name);
  };
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="xs" component="form" onSubmit={submit}>
      <DialogTitle>{title}</DialogTitle>
      <DialogContent>
        <TextField autoFocus fullWidth margin="dense" label="Name" value={name} onChange={(e) => setName(e.target.value)} error={violation !== null && name !== ''} helperText={name === '' ? ' ' : (violation ?? ' ')} />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button type="submit" variant="contained" disabled={violation !== null}>
          {confirmLabel}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
