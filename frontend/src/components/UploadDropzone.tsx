import CloudUploadIcon from '@mui/icons-material/CloudUpload';
import PhotoCameraIcon from '@mui/icons-material/PhotoCamera';
import Button from '@mui/material/Button';
import Paper from '@mui/material/Paper';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { useState } from 'react';
import type { DragEvent } from 'react';
import { useFilePicker } from '../hooks/useFilePicker';
import { HiddenFileInput } from './HiddenFileInput';

export interface UploadDropzoneProps {
  readonly onFiles: (files: readonly File[]) => void;
  readonly disabled?: boolean;
}

export function UploadDropzone({ onFiles, disabled = false }: UploadDropzoneProps) {
  const [dragging, setDragging] = useState(false);
  const picker = useFilePicker(onFiles);
  const camera = useFilePicker(onFiles);
  const drop = (event: DragEvent) => {
    event.preventDefault();
    setDragging(false);
    onFiles(Array.from(event.dataTransfer.files));
  };
  return (
    <Paper
      variant="outlined"
      onDragOver={(e) => { e.preventDefault(); setDragging(true); }}
      onDragLeave={() => setDragging(false)}
      onDrop={drop}
      sx={{ p: 2, mb: 2, border: '2px dashed', borderColor: dragging ? 'primary.light' : 'primary.main', bgcolor: dragging ? 'action.selected' : 'background.paper' }}
    >
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} alignItems="center" justifyContent="center">
        <Typography color="text.secondary">Drag and drop files here</Typography>
        <Button variant="outlined" startIcon={<CloudUploadIcon />} disabled={disabled} onClick={picker.open}>
          Choose files
        </Button>
        <Button variant="outlined" startIcon={<PhotoCameraIcon />} disabled={disabled} onClick={camera.open}>
          Take photo
        </Button>
      </Stack>
      <HiddenFileInput inputRef={picker.inputRef} onChange={picker.onChange} label="Choose files to upload" />
      <HiddenFileInput inputRef={camera.inputRef} onChange={camera.onChange} label="Take a photo to upload" capture="environment" accept="image/*" />
    </Paper>
  );
}
