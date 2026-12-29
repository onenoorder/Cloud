import FolderIcon from '@mui/icons-material/Folder';
import SettingsIcon from '@mui/icons-material/Settings';
import BottomNavigation from '@mui/material/BottomNavigation';
import BottomNavigationAction from '@mui/material/BottomNavigationAction';
import Paper from '@mui/material/Paper';
import { Link, useLocation } from 'react-router-dom';

const SETTINGS_PATH = '/settings';

export function BottomNavBar() {
  const { pathname } = useLocation();
  const value = pathname.startsWith(SETTINGS_PATH) ? SETTINGS_PATH : '/';
  return (
    <Paper elevation={3} sx={{ position: 'fixed', bottom: 0, left: 0, right: 0, display: { md: 'none' }, zIndex: 'appBar' }}>
      <BottomNavigation showLabels value={value} sx={{ bgcolor: 'brand.appBar', '& .MuiBottomNavigationAction-root': { color: 'brand.contrastText', opacity: 0.8 }, '& .Mui-selected': { opacity: 1 } }}>
        <BottomNavigationAction component={Link} to="/" value="/" label="Files" icon={<FolderIcon />} />
        <BottomNavigationAction component={Link} to={SETTINGS_PATH} value={SETTINGS_PATH} label="Settings" icon={<SettingsIcon />} />
      </BottomNavigation>
    </Paper>
  );
}
