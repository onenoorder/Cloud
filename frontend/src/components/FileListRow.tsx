import MoreVertIcon from '@mui/icons-material/MoreVert';
import Checkbox from '@mui/material/Checkbox';
import IconButton from '@mui/material/IconButton';
import ListItem from '@mui/material/ListItem';
import ListItemButton from '@mui/material/ListItemButton';
import ListItemIcon from '@mui/material/ListItemIcon';
import ListItemText from '@mui/material/ListItemText';
import type { MouseEvent } from 'react';
import type { BrowserItem } from '../hooks/browserItems';
import { ItemFormatter } from './ItemFormatter';
import { ItemIcon } from './ItemIcon';

const formatter = new ItemFormatter();

export interface FileListRowProps {
  readonly item: BrowserItem;
  readonly selected: boolean;
  readonly onPrimary: (item: BrowserItem) => void;
  readonly onToggle: (id: string) => void;
  readonly onMenu: (item: BrowserItem, anchor: HTMLElement) => void;
}

export function FileListRow({ item, selected, onPrimary, onToggle, onMenu }: FileListRowProps) {
  const openMenu = (event: MouseEvent<HTMLElement>) => {
    event.preventDefault();
    onMenu(item, event.currentTarget);
  };
  return (
    <ListItem
      disablePadding
      divider
      secondaryAction={
        <IconButton edge="end" aria-label={`Actions for ${item.name}`} onClick={openMenu}>
          <MoreVertIcon />
        </IconButton>
      }
    >
      <ListItemButton selected={selected} onClick={() => onPrimary(item)} onContextMenu={openMenu}>
        <Checkbox
          edge="start"
          checked={selected}
          onClick={(e) => e.stopPropagation()}
          onChange={() => onToggle(item.id)}
          slotProps={{ input: { 'aria-label': `Select ${item.name}` } }}
        />
        <ListItemIcon sx={{ minWidth: 40 }}>
          <ItemIcon kind={item.kind} />
        </ListItemIcon>
        <ListItemText primary={item.name} secondary={formatter.details(item.size, item.modifiedAt)} slotProps={{ primary: { noWrap: true } }} />
      </ListItemButton>
    </ListItem>
  );
}
