import CloudUploadIcon from '@mui/icons-material/CloudUpload';
import DriveFolderUploadIcon from '@mui/icons-material/DriveFolderUpload';
import PhotoCameraIcon from '@mui/icons-material/PhotoCamera';
import Button from '@mui/material/Button';
import Paper from '@mui/material/Paper';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import type { DragEvent } from 'react';
import { useFilePicker } from '../hooks/useFilePicker';
import type { UploadEntry } from '../hooks/useUploadEntry';
import { HiddenFileInput } from './HiddenFileInput';

export interface UploadDropzoneProps {
  readonly entry: UploadEntry;
}

function DropzoneActions({ entry }: UploadDropzoneProps) {
  const picker = useFilePicker(entry.addFiles);
  const camera = useFilePicker(entry.addFiles);
  const folder = useFilePicker(entry.addFolderFiles);
  const folderButton = entry.folderSupported ? (
    <Button variant="outlined" startIcon={<DriveFolderUploadIcon />} disabled={!entry.enabled} onClick={folder.open}>
      Choose folder
    </Button>
  ) : null;
  return (
    <>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} alignItems="center" justifyContent="center">
        <Typography color="text.secondary">Drag and drop files or folders here</Typography>
        <Button variant="outlined" startIcon={<CloudUploadIcon />} disabled={!entry.enabled} onClick={picker.open}>
          Choose files
        </Button>
        {folderButton}
        <Button variant="outlined" startIcon={<PhotoCameraIcon />} disabled={!entry.enabled} onClick={camera.open}>
          Take photo
        </Button>
      </Stack>
      <HiddenFileInput inputRef={picker.inputRef} onChange={picker.onChange} label="Choose files to upload" />
      <HiddenFileInput inputRef={folder.inputRef} onChange={folder.onChange} label="Choose a folder to upload" directory />
      <HiddenFileInput inputRef={camera.inputRef} onChange={camera.onChange} label="Take a photo to upload" capture="environment" accept="image/*" />
    </>
  );
}

export function UploadDropzone({ entry }: UploadDropzoneProps) {
  const [dragging, setDragging] = useState(false);
  const drop = (event: DragEvent) => {
    event.preventDefault();
    setDragging(false);
    entry.addDrop(event.dataTransfer);
  };
  return (
    <Paper
      variant="outlined"
      onDragOver={(e) => { e.preventDefault(); setDragging(true); }}
      onDragLeave={() => setDragging(false)}
      onDrop={drop}
      sx={{ p: 2, mb: 2, border: '2px dashed', borderColor: dragging ? 'primary.light' : 'primary.main', bgcolor: dragging ? 'action.selected' : 'background.paper' }}
    >
      <DropzoneActions entry={entry} />
    </Paper>
  );
}
