import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogContentText from '@mui/material/DialogContentText';
import DialogTitle from '@mui/material/DialogTitle';
import List from '@mui/material/List';
import ListItem from '@mui/material/ListItem';
import ListItemText from '@mui/material/ListItemText';
import type { UploadPlan } from '../api/upload/folderUploadTypes';

export interface UploadPrecheckDialogProps {
  readonly plan: UploadPlan;
  readonly onContinue: () => void;
  readonly onCancel: () => void;
}

const QUOTA_MESSAGE = 'The selection is larger than your remaining storage space, so it cannot be uploaded.';

export function UploadPrecheckDialog({ plan, onContinue, onCancel }: UploadPrecheckDialogProps) {
  const issues = plan.invalid.map((issue) => (
    <ListItem key={issue.path} disableGutters>
      <ListItemText primary={issue.path} secondary={issue.reason} />
    </ListItem>
  ));
  return (
    <Dialog open onClose={onCancel} fullWidth maxWidth="sm">
      <DialogTitle>Check before uploading</DialogTitle>
      <DialogContent>
        {plan.quotaExceeded ? <DialogContentText>{QUOTA_MESSAGE}</DialogContentText> : null}
        {issues.length === 0 ? null : <DialogContentText>These items have names that cannot be stored and will be skipped:</DialogContentText>}
        <List dense aria-label="Invalid items">{issues}</List>
      </DialogContent>
      <DialogActions>
        <Button onClick={onCancel}>Cancel</Button>
        <Button variant="contained" disabled={plan.quotaExceeded} onClick={onContinue}>
          {issues.length === 0 ? 'Continue' : 'Skip invalid items and continue'}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
