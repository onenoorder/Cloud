import Box from '@mui/material/Box';
import Toolbar from '@mui/material/Toolbar';
import useMediaQuery from '@mui/material/useMediaQuery';
import { useTheme } from '@mui/material/styles';
import { useState } from 'react';
import { Outlet } from 'react-router-dom';
import { BottomNavBar } from './BottomNavBar';
import { ErrorBoundary } from './ErrorBoundary';
import { NavDrawer } from './NavDrawer';
import { TopBar } from './TopBar';

export interface ShellContext {
  readonly filter: string;
}

export function AppShell() {
  const [filter, setFilter] = useState('');
  const [navOpen, setNavOpen] = useState(false);
  const permanent = useMediaQuery(useTheme().breakpoints.up('md'));
  return (
    <Box sx={{ display: 'flex', minHeight: '100vh', bgcolor: 'background.default' }}>
      <TopBar filter={filter} onFilterChange={setFilter} onMenuClick={() => setNavOpen(true)} />
      <NavDrawer permanent={permanent} open={navOpen} onClose={() => setNavOpen(false)} />
      <Box component="main" sx={{ flexGrow: 1, minWidth: 0, p: { xs: 1, sm: 2 }, pb: { xs: 10, md: 2 } }}>
        <Toolbar />
        <ErrorBoundary>
          <Outlet context={{ filter } satisfies ShellContext} />
        </ErrorBoundary>
      </Box>
      <BottomNavBar />
    </Box>
  );
}
