import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogContentText from '@mui/material/DialogContentText';
import DialogTitle from '@mui/material/DialogTitle';
import type { ConflictMode } from '../api/upload/folderUploadTypes';

export interface UploadConflictDialogProps {
  readonly names: readonly string[];
  readonly onChoose: (mode: ConflictMode) => void;
  readonly onCancel: () => void;
}

export function UploadConflictDialog({ names, onChoose, onCancel }: UploadConflictDialogProps) {
  return (
    <Dialog open onClose={onCancel} fullWidth maxWidth="sm">
      <DialogTitle>Folder already exists</DialogTitle>
      <DialogContent>
        <DialogContentText>
          {`A folder named ${names.map((name) => `"${name}"`).join(', ')} already exists here. Merge reuses it and skips files that already exist. Keep both uploads the new folder under a numbered name.`}
        </DialogContentText>
      </DialogContent>
      <DialogActions>
        <Button onClick={onCancel}>Cancel</Button>
        <Button onClick={() => onChoose('keepBoth')}>Keep both</Button>
        <Button variant="contained" onClick={() => onChoose('merge')}>
          Merge
        </Button>
      </DialogActions>
    </Dialog>
  );
}
