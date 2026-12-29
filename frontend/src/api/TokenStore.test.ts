import { InMemoryRefreshTokenStore, SessionStorageRefreshTokenStore, TokenStore } from './TokenStore';
import { aSession } from '../test-utils/fakes';

describe('TokenStore', () => {
  it('keeps the access token and persists the refresh token when a session is accepted', () => {
    // Arrange
    const refresh = new InMemoryRefreshTokenStore();
    const sut = new TokenStore(refresh);

    // Act
    sut.accept(aSession());

    // Assert
    expect([sut.getAccessToken(), sut.getRefreshToken()]).toEqual(['access-1', 'refresh-1']);
  });

  it('removes both tokens and notifies listeners when cleared', () => {
    // Arrange
    const sut = new TokenStore(new InMemoryRefreshTokenStore());
    const listener = vi.fn();
    sut.onCleared(listener);
    sut.accept(aSession());

    // Act
    sut.clear();

    // Assert
    expect([sut.getAccessToken(), sut.getRefreshToken(), listener.mock.calls.length]).toEqual([null, null, 1]);
  });

  it.each([
    ['in the future', new Date('2100-01-01T00:00:00Z'), false],
    ['in the past', new Date('2000-01-01T00:00:00Z'), true],
    ['unknown', null, false],
  ])('reports the expiry as %s when the access token expiry is checked', (_label, expiresAt, expected) => {
    // Arrange
    const sut = new TokenStore(new InMemoryRefreshTokenStore(), () => Date.parse('2050-01-01T00:00:00Z'));
    sut.accept(aSession({ expiresAt }));

    // Act
    const expiring = sut.isAccessTokenExpiring();

    // Assert
    expect(expiring).toBe(expected);
  });

  it('is not expiring when no access token exists', () => {
    // Arrange
    const sut = new TokenStore(new InMemoryRefreshTokenStore());

    // Act
    const expiring = sut.isAccessTokenExpiring();

    // Assert
    expect(expiring).toBe(false);
  });
});

describe('SessionStorageRefreshTokenStore', () => {
  it('writes and reads the refresh token through the injected storage when used', () => {
    // Arrange
    const storage = window.sessionStorage;
    const sut = new SessionStorageRefreshTokenStore(storage);

    // Act
    sut.write('r-1');

    // Assert
    expect(sut.read()).toBe('r-1');
  });

  it('removes the refresh token from the storage when cleared', () => {
    // Arrange
    const sut = new SessionStorageRefreshTokenStore(window.sessionStorage);
    sut.write('r-1');

    // Act
    sut.clear();

    // Assert
    expect(sut.read()).toBeNull();
  });
});

describe('InMemoryRefreshTokenStore', () => {
  it('forgets the token when cleared', () => {
    // Arrange
    const sut = new InMemoryRefreshTokenStore();
    sut.write('r-1');

    // Act
    sut.clear();

    // Assert
    expect(sut.read()).toBeNull();
  });
});
