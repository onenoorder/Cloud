import { createTheme } from '@mui/material/styles';
import type { PaletteMode, PaletteOptions, Theme } from '@mui/material/styles';

interface IconPalette {
  main: string;
}

interface BrandPalette {
  appBar: string;
  nav: string;
  contrastText: string;
}

interface GradientPalette {
  auth: string;
}

declare module '@mui/material/styles' {
  interface Palette {
    folder: IconPalette;
    file: IconPalette;
    brand: BrandPalette;
    gradient: GradientPalette;
  }
  interface PaletteOptions {
    folder?: IconPalette;
    file?: IconPalette;
    brand?: BrandPalette;
    gradient?: GradientPalette;
  }
}

const BLUE_900 = '#0D47A1';
const BLUE_800 = '#1565C0';
const BLUE_400 = '#42A5F5';
const BLUE_100 = '#BBDEFB';

const shared: PaletteOptions = {
  secondary: { main: '#00B0FF' },
  folder: { main: '#1E88E5' },
  file: { main: '#64B5F6' },
  brand: { appBar: BLUE_800, nav: BLUE_900, contrastText: '#FFFFFF' },
  gradient: { auth: `linear-gradient(135deg, ${BLUE_900} 0%, ${BLUE_400} 100%)` },
};

const lightPalette: PaletteOptions = {
  ...shared,
  mode: 'light',
  primary: { main: BLUE_800, dark: BLUE_900, light: BLUE_400 },
  background: { default: '#E3F2FD', paper: '#FFFFFF' },
  text: { primary: '#0A2540' },
  divider: BLUE_100,
  action: { selected: BLUE_100 },
};

const darkPalette: PaletteOptions = {
  ...shared,
  mode: 'dark',
  primary: { main: BLUE_400, dark: BLUE_800, light: '#90CAF9' },
  background: { default: '#0A1929', paper: '#0F2744' },
  text: { primary: '#E3F2FD' },
  divider: '#1E4976',
  action: { selected: 'rgba(66, 165, 245, 0.24)' },
};

const paletteFor = (mode: PaletteMode): PaletteOptions => (mode === 'dark' ? darkPalette : lightPalette);

export const createAppTheme = (mode: PaletteMode): Theme => {
  const base = createTheme({ palette: paletteFor(mode), shape: { borderRadius: 8 } });
  return createTheme(base, {
    components: {
      MuiAppBar: { styleOverrides: { colorPrimary: { backgroundColor: base.palette.brand.appBar, color: base.palette.brand.contrastText } } },
      MuiCssBaseline: { styleOverrides: { ':focus-visible': { outline: `2px solid ${base.palette.primary.light}`, outlineOffset: 2 } } },
      MuiButton: { styleOverrides: { root: { textTransform: 'none' } } },
    },
  });
};

export const theme = createAppTheme('light');
