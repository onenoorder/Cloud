import CloseIcon from '@mui/icons-material/Close';
import IconButton from '@mui/material/IconButton';
import LinearProgress from '@mui/material/LinearProgress';
import List from '@mui/material/List';
import ListItem from '@mui/material/ListItem';
import ListItemText from '@mui/material/ListItemText';
import Paper from '@mui/material/Paper';
import type { UploadProgress } from '../api/upload/uploadTypes';

export interface UploadProgressListProps {
  readonly items: readonly UploadProgress[];
  readonly onCancel: (id: string) => void;
}

const percentOf = (item: UploadProgress): number => (item.totalBytes === 0 ? 100 : Math.round((item.loadedBytes / item.totalBytes) * 100));

const isActive = (item: UploadProgress): boolean => item.status === 'queued' || item.status === 'uploading';

const statusText = (item: UploadProgress): string => item.message ?? item.status;

function UploadProgressRow({ item, onCancel }: { readonly item: UploadProgress; readonly onCancel: (id: string) => void }) {
  const cancel = (
    <IconButton edge="end" aria-label={`Cancel upload of ${item.fileName}`} onClick={() => onCancel(item.id)}>
      <CloseIcon />
    </IconButton>
  );
  return (
    <ListItem secondaryAction={isActive(item) ? cancel : null}>
      <ListItemText
        primary={item.fileName}
        secondary={
          <>
            {statusText(item)}
            <LinearProgress
              variant="determinate"
              value={percentOf(item)}
              aria-label={`Upload progress of ${item.fileName}`}
              sx={{ mt: 0.5, bgcolor: 'divider', '& .MuiLinearProgress-bar': { bgcolor: 'primary.light' } }}
            />
          </>
        }
        slotProps={{ secondary: { component: 'div' } }}
      />
    </ListItem>
  );
}

export function UploadProgressList({ items, onCancel }: UploadProgressListProps) {
  const rows = items.map((item) => <UploadProgressRow key={item.id} item={item} onCancel={onCancel} />);
  return items.length === 0 ? null : (
    <Paper variant="outlined" sx={{ mb: 2 }}>
      <List aria-label="Uploads" dense>{rows}</List>
    </Paper>
  );
}
