import Button from '@mui/material/Button';
import Paper from '@mui/material/Paper';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

export interface SelectionBarProps {
  readonly count: number;
  readonly onClear: () => void;
  readonly onDelete: () => void;
}

export function SelectionBar({ count, onClear, onDelete }: SelectionBarProps) {
  const bar = (
    <Paper variant="outlined" sx={{ p: 1, mb: 1, bgcolor: 'action.selected' }}>
      <Stack direction="row" spacing={1} alignItems="center">
        <Typography sx={{ flexGrow: 1 }}>{count} selected</Typography>
        <Button onClick={onClear}>Clear selection</Button>
        <Button color="error" onClick={onDelete}>
          Delete selected
        </Button>
      </Stack>
    </Paper>
  );
  return count === 0 ? null : bar;
}
