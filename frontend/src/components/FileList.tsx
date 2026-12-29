import List from '@mui/material/List';
import Paper from '@mui/material/Paper';
import Typography from '@mui/material/Typography';
import type { BrowserItem } from '../hooks/browserItems';
import { FileListRow } from './FileListRow';
import type { FileListRowProps } from './FileListRow';

export interface FileListProps extends Omit<FileListRowProps, 'item' | 'selected'> {
  readonly items: readonly BrowserItem[];
  readonly selected: ReadonlySet<string>;
}

export function FileList({ items, selected, ...handlers }: FileListProps) {
  const rows = items.map((item) => <FileListRow key={item.id} item={item} selected={selected.has(item.id)} {...handlers} />);
  const empty = <Typography sx={{ p: 3 }} color="text.secondary">This folder is empty.</Typography>;
  return (
    <Paper variant="outlined">
      <List aria-label="Files and folders" disablePadding>
        {items.length === 0 ? empty : rows}
      </List>
    </Paper>
  );
}
