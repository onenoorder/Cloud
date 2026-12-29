import { createAppTheme, theme } from './theme';

describe('theme', () => {
  it.each([
    ['primary.main', () => theme.palette.primary.main, '#1565C0'],
    ['primary.dark', () => theme.palette.primary.dark, '#0D47A1'],
    ['primary.light', () => theme.palette.primary.light, '#42A5F5'],
    ['secondary.main', () => theme.palette.secondary.main, '#00B0FF'],
    ['background.default', () => theme.palette.background.default, '#E3F2FD'],
    ['background.paper', () => theme.palette.background.paper, '#FFFFFF'],
    ['action.selected', () => theme.palette.action.selected, '#BBDEFB'],
    ['divider', () => theme.palette.divider, '#BBDEFB'],
    ['text.primary', () => theme.palette.text.primary, '#0A2540'],
    ['folder icon', () => theme.palette.folder.main, '#1E88E5'],
    ['file icon', () => theme.palette.file.main, '#64B5F6'],
    ['app bar', () => theme.palette.brand.appBar, '#1565C0'],
    ['navigation', () => theme.palette.brand.nav, '#0D47A1'],
  ])('uses the plan color for %s when the light theme is created', (_token, read, expected) => {
    // Arrange

    // Act
    const color = read();

    // Assert
    expect(color).toBe(expected);
  });

  it('uses the blue gradient for the auth pages when the light theme is created', () => {
    // Arrange

    // Act
    const gradient = theme.palette.gradient.auth;

    // Assert
    expect(gradient).toContain('#0D47A1');
    expect(gradient).toContain('#42A5F5');
  });

  it('uses the navy background when the dark theme is created', () => {
    // Arrange

    // Act
    const dark = createAppTheme('dark');

    // Assert
    expect([dark.palette.mode, dark.palette.background.default]).toEqual(['dark', '#0A1929']);
  });

  it('keeps the folder and file icon colors when the dark theme is created', () => {
    // Arrange

    // Act
    const dark = createAppTheme('dark');

    // Assert
    expect([dark.palette.folder.main, dark.palette.file.main]).toEqual(['#1E88E5', '#64B5F6']);
  });
});
