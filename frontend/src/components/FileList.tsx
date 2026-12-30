import List from '@mui/material/List';
import Paper from '@mui/material/Paper';
import type { BrowserItem } from '../hooks/browserItems';
import { EmptyFolderPlaceholder } from './EmptyFolderPlaceholder';
import { FileListRow } from './FileListRow';
import type { FileListRowProps } from './FileListRow';

export interface FileListProps extends Omit<FileListRowProps, 'item' | 'selected'> {
  readonly items: readonly BrowserItem[];
  readonly selected: ReadonlySet<string>;
  readonly canCreate: boolean;
  readonly onNewFolder: () => void;
}

export function FileList({ items, selected, canCreate, onNewFolder, ...handlers }: FileListProps) {
  const rows = items.map((item) => <FileListRow key={item.id} item={item} selected={selected.has(item.id)} {...handlers} />);
  const empty = <EmptyFolderPlaceholder canCreate={canCreate} onNewFolder={onNewFolder} />;
  return (
    <Paper variant="outlined">
      <List aria-label="Files and folders" disablePadding>
        {items.length === 0 ? empty : rows}
      </List>
    </Paper>
  );
}
