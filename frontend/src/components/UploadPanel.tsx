import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import LinearProgress from '@mui/material/LinearProgress';
import List from '@mui/material/List';
import ListItem from '@mui/material/ListItem';
import ListItemText from '@mui/material/ListItemText';
import Paper from '@mui/material/Paper';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import type { FolderUploadState } from '../api/upload/folderUploadTypes';
import { UploadStateFormatter } from './UploadStateFormatter';

const formatter = new UploadStateFormatter();
const PREVIEW_LIMIT = 5;

export interface UploadPanelProps {
  readonly state: FolderUploadState;
  readonly onCancel: () => void;
  readonly onRetry: () => void;
  readonly onDismiss: () => void;
}

function PanelLines({ label, lines }: { readonly label: string; readonly lines: readonly string[] }) {
  const items = formatter.preview(lines, PREVIEW_LIMIT).map((line, index) => (
    <ListItem key={`${index}-${line}`} disableGutters>
      <ListItemText primary={line} />
    </ListItem>
  ));
  return lines.length === 0 ? null : <List dense aria-label={label}>{items}</List>;
}

function PanelActions({ state, onCancel, onRetry, onDismiss }: UploadPanelProps) {
  const finished = state.status === 'finished';
  const canRetry = finished && state.failed.length > 0 && state.stopMessage === null;
  return (
    <Stack direction="row" spacing={1}>
      {finished ? null : <Button onClick={onCancel}>Cancel upload</Button>}
      {canRetry ? <Button onClick={onRetry}>Retry failed</Button> : null}
      {finished ? <Button onClick={onDismiss}>Close</Button> : null}
    </Stack>
  );
}

export function UploadPanel(props: UploadPanelProps) {
  const { state } = props;
  const failures = state.failed.map((file) => `${file.name}: ${file.message}`);
  return state.status === 'idle' ? null : (
    <Paper variant="outlined" sx={{ p: 2, mb: 2, display: 'grid', gap: 1 }} aria-label="Folder upload">
      <Typography variant="subtitle1" component="h2">{formatter.title(state)}</Typography>
      <LinearProgress variant="determinate" value={formatter.percent(state)} aria-label="Overall upload progress" sx={{ bgcolor: 'divider', '& .MuiLinearProgress-bar': { bgcolor: 'primary.light' } }} />
      <Typography variant="body2" color="text.secondary">{formatter.progress(state)}</Typography>
      {state.stopMessage === null ? null : <Alert severity="error">{state.stopMessage}</Alert>}
      <Typography variant="body2">{formatter.summary(state)}</Typography>
      <PanelLines label="Failed files" lines={failures} />
      <PanelLines label="Skipped items" lines={state.skipped} />
      <PanelActions {...props} />
    </Paper>
  );
}
