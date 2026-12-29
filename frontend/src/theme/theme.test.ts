import { theme } from './theme';

describe('theme', () => {
  it('uses the blue primary color when created', () => {
    // Arrange

    // Act
    const primary = theme.palette.primary.main;

    // Assert
    expect(primary).toBe('#1565C0');
  });
});
