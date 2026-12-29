import Drawer from '@mui/material/Drawer';
import Toolbar from '@mui/material/Toolbar';
import { useNavigate } from 'react-router-dom';
import { FolderTree } from './FolderTree';
import { useFolderRoute } from '../hooks/useFolderRoute';

export const DRAWER_WIDTH = 260;

export interface NavDrawerProps {
  readonly permanent: boolean;
  readonly open: boolean;
  readonly onClose: () => void;
}

export function NavDrawer({ permanent, open, onClose }: NavDrawerProps) {
  const { currentFolderId, openFolder } = useFolderRoute(useNavigate());
  return (
    <Drawer
      variant={permanent ? 'permanent' : 'temporary'}
      open={permanent || open}
      onClose={onClose}
      ModalProps={{ keepMounted: true }}
      sx={{ width: DRAWER_WIDTH, '& .MuiDrawer-paper': { width: DRAWER_WIDTH, bgcolor: 'brand.nav', color: 'brand.contrastText' } }}
    >
      <Toolbar />
      <FolderTree onDark selectedId={currentFolderId} onSelect={(id) => { openFolder(id); onClose(); }} />
    </Drawer>
  );
}
