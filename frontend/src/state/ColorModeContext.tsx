import { createContext, useCallback, useContext, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import CssBaseline from '@mui/material/CssBaseline';
import useMediaQuery from '@mui/material/useMediaQuery';
import { ThemeProvider } from '@mui/material/styles';
import type { PaletteMode } from '@mui/material/styles';
import { createAppTheme } from '../theme/theme';
import { requireContext } from './requireContext';

export interface ColorModeValue {
  readonly mode: PaletteMode;
  toggle(): void;
}

const ColorModeContext = createContext<ColorModeValue | null>(null);

const opposite = (mode: PaletteMode): PaletteMode => (mode === 'dark' ? 'light' : 'dark');

function useColorModeState(): ColorModeValue {
  const prefersDark = useMediaQuery('(prefers-color-scheme: dark)');
  const [override, setOverride] = useState<PaletteMode | null>(null);
  const mode: PaletteMode = override ?? (prefersDark ? 'dark' : 'light');
  const toggle = useCallback(() => setOverride(opposite(mode)), [mode]);
  return useMemo(() => ({ mode, toggle }), [mode, toggle]);
}

export function ColorModeProvider({ children }: { readonly children: ReactNode }) {
  const value = useColorModeState();
  const theme = useMemo(() => createAppTheme(value.mode), [value.mode]);
  return (
    <ColorModeContext.Provider value={value}>
      <ThemeProvider theme={theme}>
        <CssBaseline />
        {children}
      </ThemeProvider>
    </ColorModeContext.Provider>
  );
}

export function useColorMode(): ColorModeValue {
  return requireContext(useContext(ColorModeContext), 'ColorModeProvider');
}
