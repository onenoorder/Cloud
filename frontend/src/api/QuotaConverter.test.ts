import { QuotaConverter } from './QuotaConverter';

describe('QuotaConverter', () => {
  it.each([
    ['10', 10 * 1024 ** 3],
    ['0,5', 512 * 1024 ** 2],
    [' 1.5 ', 1.5 * 1024 ** 3],
    ['0', 0],
  ])('converts %s gigabytes to bytes', (text, expected) => {
    // Arrange
    const sut = new QuotaConverter();

    // Act
    const bytes = sut.toBytes(text);

    // Assert
    expect(bytes).toBe(expected);
  });

  it.each([[''], ['abc'], ['-1'], ['1e400']])('rejects %s when converting to bytes', (text) => {
    // Arrange
    const sut = new QuotaConverter();

    // Act
    const bytes = sut.toBytes(text);

    // Assert
    expect(bytes).toBeNull();
  });

  it('formats bytes as gigabytes with at most two decimals', () => {
    // Arrange
    const sut = new QuotaConverter();

    // Act
    const text = sut.toGigabytes(1.5 * 1024 ** 3);

    // Assert
    expect(text).toBe('1.5');
  });
});
