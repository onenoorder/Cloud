import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

export interface EmptyFolderPlaceholderProps {
  readonly canCreate: boolean;
  readonly onNewFolder: () => void;
}

export function EmptyFolderPlaceholder({ canCreate, onNewFolder }: EmptyFolderPlaceholderProps) {
  return (
    <Stack spacing={1} sx={{ p: 3 }} alignItems="flex-start">
      <Typography color="text.secondary">This folder is empty.</Typography>
      <Button variant="outlined" disabled={!canCreate} onClick={onNewFolder}>
        Create folder
      </Button>
    </Stack>
  );
}
