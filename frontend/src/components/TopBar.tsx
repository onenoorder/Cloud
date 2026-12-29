import CloudIcon from '@mui/icons-material/Cloud';
import MenuIcon from '@mui/icons-material/Menu';
import SearchIcon from '@mui/icons-material/Search';
import AppBar from '@mui/material/AppBar';
import Box from '@mui/material/Box';
import IconButton from '@mui/material/IconButton';
import InputAdornment from '@mui/material/InputAdornment';
import TextField from '@mui/material/TextField';
import Toolbar from '@mui/material/Toolbar';
import Typography from '@mui/material/Typography';
import { ColorModeToggle, UserMenu } from './UserMenu';

export interface TopBarProps {
  readonly filter: string;
  readonly onFilterChange: (value: string) => void;
  readonly onMenuClick: () => void;
}

export function TopBar({ filter, onFilterChange, onMenuClick }: TopBarProps) {
  return (
    <AppBar position="fixed" sx={{ zIndex: (t) => t.zIndex.drawer + 1 }}>
      <Toolbar sx={{ gap: 1 }}>
        <IconButton color="inherit" edge="start" aria-label="Open navigation" onClick={onMenuClick} sx={{ display: { md: 'none' } }}>
          <MenuIcon />
        </IconButton>
        <CloudIcon />
        <Typography variant="h6" component="span" sx={{ display: { xs: 'none', sm: 'block' } }}>
          EpicCloud
        </Typography>
        <Box sx={{ flexGrow: 1 }}>
          <TextField
            size="small"
            type="search"
            placeholder="Search this folder"
            value={filter}
            onChange={(e) => onFilterChange(e.target.value)}
            slotProps={{
              htmlInput: { 'aria-label': 'Search this folder' },
              input: { startAdornment: <InputAdornment position="start"><SearchIcon /></InputAdornment> },
            }}
            sx={{ width: '100%', maxWidth: 420, bgcolor: 'background.paper', borderRadius: 1 }}
          />
        </Box>
        <ColorModeToggle />
        <UserMenu />
      </Toolbar>
    </AppBar>
  );
}
