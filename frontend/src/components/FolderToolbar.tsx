import CreateNewFolderIcon from '@mui/icons-material/CreateNewFolder';
import DriveFolderUploadIcon from '@mui/icons-material/DriveFolderUpload';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import { useFilePicker } from '../hooks/useFilePicker';
import type { UploadEntry } from '../hooks/useUploadEntry';
import { HiddenFileInput } from './HiddenFileInput';

export interface FolderToolbarProps {
  readonly entry: UploadEntry;
  readonly onNewFolder: () => void;
}

export function FolderToolbar({ entry, onNewFolder }: FolderToolbarProps) {
  const folder = useFilePicker(entry.addFolderFiles);
  return (
    <Stack direction="row" spacing={1} sx={{ mb: 2 }} role="toolbar" aria-label="Folder actions">
      <Button variant="outlined" startIcon={<CreateNewFolderIcon />} disabled={!entry.enabled} onClick={onNewFolder}>
        New folder
      </Button>
      {entry.folderSupported ? (
        <Button variant="outlined" startIcon={<DriveFolderUploadIcon />} disabled={!entry.enabled} onClick={folder.open}>
          Upload folder
        </Button>
      ) : null}
      <HiddenFileInput inputRef={folder.inputRef} onChange={folder.onChange} label="Pick a folder to upload" directory />
    </Stack>
  );
}
