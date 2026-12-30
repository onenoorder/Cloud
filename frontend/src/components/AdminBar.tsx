import CloudIcon from '@mui/icons-material/Cloud';
import AppBar from '@mui/material/AppBar';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Toolbar from '@mui/material/Toolbar';
import Typography from '@mui/material/Typography';
import { useAuth } from '../hooks/useAuth';
import { ColorModeToggle } from './UserMenu';

export function AdminBar() {
  const { logout } = useAuth();
  return (
    <AppBar position="static">
      <Toolbar sx={{ gap: 1 }}>
        <CloudIcon />
        <Typography variant="h6" component="span" sx={{ flexGrow: 1 }}>
          EpicCloud administration
        </Typography>
        <ColorModeToggle />
        <Box>
          <Button color="inherit" onClick={() => void logout()}>
            Sign out
          </Button>
        </Box>
      </Toolbar>
    </AppBar>
  );
}
