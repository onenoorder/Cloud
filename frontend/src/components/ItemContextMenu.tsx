import CreateNewFolderIcon from '@mui/icons-material/CreateNewFolder';
import DeleteIcon from '@mui/icons-material/Delete';
import DownloadIcon from '@mui/icons-material/Download';
import DriveFileMoveIcon from '@mui/icons-material/DriveFileMove';
import EditIcon from '@mui/icons-material/Edit';
import ListItemIcon from '@mui/material/ListItemIcon';
import Menu from '@mui/material/Menu';
import MenuItem from '@mui/material/MenuItem';
import type { BrowserItem, MenuTarget } from '../hooks/browserItems';

export interface ItemContextMenuProps {
  readonly target: MenuTarget | null;
  readonly canCreate: boolean;
  readonly onClose: () => void;
  readonly onNewFolder: (item: BrowserItem) => void;
  readonly onRename: (item: BrowserItem) => void;
  readonly onMove: (item: BrowserItem) => void;
  readonly onDelete: (item: BrowserItem) => void;
  readonly onDownload: (item: BrowserItem) => void;
}

export function ItemContextMenu({ target, canCreate, onClose, onNewFolder, onRename, onMove, onDelete, onDownload }: ItemContextMenuProps) {
  const choose = (action: (item: BrowserItem) => void) => () => {
    onClose();
    if (target !== null) {
      action(target.item);
    }
  };
  const download =
    target?.item.kind === 'file' ? (
      <MenuItem onClick={choose(onDownload)}>
        <ListItemIcon><DownloadIcon fontSize="small" /></ListItemIcon>
        Download
      </MenuItem>
    ) : null;
  const newFolder =
    target?.item.kind === 'folder' ? (
      <MenuItem disabled={!canCreate} onClick={choose(onNewFolder)}>
        <ListItemIcon><CreateNewFolderIcon fontSize="small" /></ListItemIcon>
        New folder
      </MenuItem>
    ) : null;
  return (
    <Menu anchorEl={target?.anchor} open={target !== null} onClose={onClose}>
      {download}
      {newFolder}
      <MenuItem onClick={choose(onRename)}>
        <ListItemIcon><EditIcon fontSize="small" /></ListItemIcon>
        Rename
      </MenuItem>
      <MenuItem onClick={choose(onMove)}>
        <ListItemIcon><DriveFileMoveIcon fontSize="small" /></ListItemIcon>
        Move
      </MenuItem>
      <MenuItem onClick={choose(onDelete)}>
        <ListItemIcon><DeleteIcon fontSize="small" /></ListItemIcon>
        Delete
      </MenuItem>
    </Menu>
  );
}
