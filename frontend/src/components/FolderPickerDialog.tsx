import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import { useState } from 'react';
import { FolderTree } from './FolderTree';

export interface FolderPickerDialogProps {
  readonly title: string;
  readonly excludeId?: string;
  readonly onPick: (folderId: string) => void;
  readonly onClose: () => void;
}

export function FolderPickerDialog({ title, excludeId, onPick, onClose }: FolderPickerDialogProps) {
  const [target, setTarget] = useState<string | undefined>(undefined);
  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="xs">
      <DialogTitle>{title}</DialogTitle>
      <DialogContent dividers>
        <FolderTree selectedId={target} excludeId={excludeId} onSelect={setTarget} />
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Cancel</Button>
        <Button variant="contained" disabled={target === undefined} onClick={() => target !== undefined && onPick(target)}>
          Move here
        </Button>
      </DialogActions>
    </Dialog>
  );
}
