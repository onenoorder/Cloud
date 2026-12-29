import AddIcon from '@mui/icons-material/Add';
import CreateNewFolderIcon from '@mui/icons-material/CreateNewFolder';
import UploadFileIcon from '@mui/icons-material/UploadFile';
import Fab from '@mui/material/Fab';
import ListItemIcon from '@mui/material/ListItemIcon';
import Menu from '@mui/material/Menu';
import MenuItem from '@mui/material/MenuItem';
import { useState } from 'react';
import { useFilePicker } from '../hooks/useFilePicker';
import { HiddenFileInput } from './HiddenFileInput';

export interface AddFabProps {
  readonly onFiles: (files: readonly File[]) => void;
  readonly onNewFolder: () => void;
}

export function AddFab({ onFiles, onNewFolder }: AddFabProps) {
  const picker = useFilePicker(onFiles);
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const choose = (action: () => void) => () => {
    setAnchor(null);
    action();
  };
  return (
    <>
      <Fab color="secondary" aria-label="Add" onClick={(e) => setAnchor(e.currentTarget)} sx={{ position: 'fixed', right: 16, bottom: { xs: 72, md: 24 } }}>
        <AddIcon />
      </Fab>
      <Menu anchorEl={anchor} open={anchor !== null} onClose={() => setAnchor(null)} anchorOrigin={{ vertical: 'top', horizontal: 'right' }} transformOrigin={{ vertical: 'bottom', horizontal: 'right' }}>
        <MenuItem onClick={choose(picker.open)}>
          <ListItemIcon><UploadFileIcon fontSize="small" /></ListItemIcon>
          Upload
        </MenuItem>
        <MenuItem onClick={choose(onNewFolder)}>
          <ListItemIcon><CreateNewFolderIcon fontSize="small" /></ListItemIcon>
          New folder
        </MenuItem>
      </Menu>
      <HiddenFileInput inputRef={picker.inputRef} onChange={picker.onChange} label="Upload files" />
    </>
  );
}
