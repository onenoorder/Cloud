import FolderIcon from '@mui/icons-material/Folder';
import InsertDriveFileIcon from '@mui/icons-material/InsertDriveFile';
import type { ItemKind } from '../hooks/browserItems';

export function ItemIcon({ kind }: { readonly kind: ItemKind }) {
  const icons = {
    folder: <FolderIcon sx={{ color: 'folder.main' }} />,
    file: <InsertDriveFileIcon sx={{ color: 'file.main' }} />,
  };
  return icons[kind];
}
