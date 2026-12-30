import AddIcon from '@mui/icons-material/Add';
import CreateNewFolderIcon from '@mui/icons-material/CreateNewFolder';
import DriveFolderUploadIcon from '@mui/icons-material/DriveFolderUpload';
import UploadFileIcon from '@mui/icons-material/UploadFile';
import Fab from '@mui/material/Fab';
import ListItemIcon from '@mui/material/ListItemIcon';
import Menu from '@mui/material/Menu';
import MenuItem from '@mui/material/MenuItem';
import { useState } from 'react';
import { useFilePicker } from '../hooks/useFilePicker';
import type { UploadEntry } from '../hooks/useUploadEntry';
import { HiddenFileInput } from './HiddenFileInput';

export interface AddFabProps {
  readonly entry: UploadEntry;
  readonly onNewFolder: () => void;
}

export function AddFab({ entry, onNewFolder }: AddFabProps) {
  const picker = useFilePicker(entry.addFiles);
  const folderPicker = useFilePicker(entry.addFolderFiles);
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
        <MenuItem disabled={!entry.enabled} onClick={choose(picker.open)}>
          <ListItemIcon><UploadFileIcon fontSize="small" /></ListItemIcon>
          Upload
        </MenuItem>
        {entry.folderSupported ? (
          <MenuItem disabled={!entry.enabled} onClick={choose(folderPicker.open)}>
            <ListItemIcon><DriveFolderUploadIcon fontSize="small" /></ListItemIcon>
            Upload folder
          </MenuItem>
        ) : null}
        <MenuItem disabled={!entry.enabled} onClick={choose(onNewFolder)}>
          <ListItemIcon><CreateNewFolderIcon fontSize="small" /></ListItemIcon>
          New folder
        </MenuItem>
      </Menu>
      <HiddenFileInput inputRef={picker.inputRef} onChange={picker.onChange} label="Upload files" />
      <HiddenFileInput inputRef={folderPicker.inputRef} onChange={folderPicker.onChange} label="Upload folder" directory />
    </>
  );
}
