import { Code, ConnectError } from '@connectrpc/connect';
import { NetworkError, UnauthorizedError } from '../errors/EpicCloudError';
import { AuthInterceptor } from './AuthInterceptor';
import { SessionManager } from './SessionManager';
import { TokenRefresher } from './TokenRefresher';
import type { SessionRefresher } from './TokenRefresher';
import { InMemoryRefreshTokenStore, TokenStore } from './TokenStore';
import { aSession, mockAuthApi } from '../test-utils/fakes';

type Handler = ReturnType<AuthInterceptor['interceptor']>;

const requestOf = (stream = false) => ({ header: new Headers(), stream }) as unknown as Parameters<Handler>[0];

const refresherReturning = (tokens: TokenStore): SessionRefresher => ({
  refresh: vi.fn(async () => {
    tokens.accept(aSession({ accessToken: 'access-2' }));
    return aSession({ accessToken: 'access-2' });
  }),
});

const signedInTokens = (expiresAt = new Date('2100-01-01T00:00:00Z')): TokenStore => {
  const tokens = new TokenStore(new InMemoryRefreshTokenStore());
  tokens.accept(aSession({ expiresAt }));
  return tokens;
};

describe('AuthInterceptor', () => {
  it('adds the bearer header when an access token exists', async () => {
    // Arrange
    const tokens = signedInTokens();
    const next = vi.fn().mockResolvedValue({});
    const request = requestOf();
    const sut = new AuthInterceptor(tokens, refresherReturning(tokens));

    // Act
    await sut.interceptor(next)(request);

    // Assert
    expect(request.header.get('Authorization')).toBe('Bearer access-1');
  });

  it('sends no header when no access token exists', async () => {
    // Arrange
    const tokens = new TokenStore(new InMemoryRefreshTokenStore());
    const request = requestOf();
    const sut = new AuthInterceptor(tokens, refresherReturning(tokens));

    // Act
    await sut.interceptor(vi.fn().mockResolvedValue({}))(request);

    // Assert
    expect(request.header.has('Authorization')).toBe(false);
  });

  it('refreshes once and retries with the new token when the server answers Unauthenticated', async () => {
    // Arrange
    const tokens = signedInTokens();
    const refresher = refresherReturning(tokens);
    const next = vi.fn().mockRejectedValueOnce(new ConnectError('expired', Code.Unauthenticated)).mockResolvedValueOnce({ ok: true });
    const request = requestOf();
    const sut = new AuthInterceptor(tokens, refresher);

    // Act
    const response = await sut.interceptor(next)(request);

    // Assert
    expect([response, refresher.refresh, request.header.get('Authorization')]).toEqual([{ ok: true }, expect.any(Function), 'Bearer access-2']);
  });

  it('rethrows the failure when the request carried no token', async () => {
    // Arrange
    const tokens = new TokenStore(new InMemoryRefreshTokenStore());
    const failure = new ConnectError('bad credentials', Code.Unauthenticated);
    const sut = new AuthInterceptor(tokens, refresherReturning(tokens));

    // Act
    const result = sut.interceptor(vi.fn().mockRejectedValue(failure))(requestOf());

    // Assert
    await expect(result).rejects.toBe(failure);
  });

  it('does not retry when the call is a stream', async () => {
    // Arrange
    const tokens = signedInTokens();
    const refresher = refresherReturning(tokens);
    const sut = new AuthInterceptor(tokens, refresher);
    const next = vi.fn().mockRejectedValue(new ConnectError('expired', Code.Unauthenticated));

    // Act
    await sut.interceptor(next)(requestOf(true)).catch(() => undefined);

    // Assert
    expect(refresher.refresh).not.toHaveBeenCalled();
  });

  it('rethrows other failures when the error is not Unauthenticated', async () => {
    // Arrange
    const tokens = signedInTokens();
    const failure = new ConnectError('down', Code.Unavailable);
    const sut = new AuthInterceptor(tokens, refresherReturning(tokens));

    // Act
    const result = sut.interceptor(vi.fn().mockRejectedValue(failure))(requestOf());

    // Assert
    await expect(result).rejects.toBe(failure);
  });

  it('refreshes before sending when the access token is about to expire', async () => {
    // Arrange
    const tokens = signedInTokens(new Date(Date.now() + 1000));
    const refresher = refresherReturning(tokens);
    const sut = new AuthInterceptor(tokens, refresher);

    // Act
    await sut.interceptor(vi.fn().mockResolvedValue({}))(requestOf());

    // Assert
    expect(refresher.refresh).toHaveBeenCalledTimes(1);
  });
});

describe('TokenRefresher', () => {
  it('stores the new session when the refresh succeeds', async () => {
    // Arrange
    const auth = mockAuthApi();
    auth.refreshToken.mockResolvedValue(aSession({ accessToken: 'new', refreshToken: 'r-new' }));
    const tokens = signedInTokens();
    const sut = new TokenRefresher(auth, tokens);

    // Act
    await sut.refresh();

    // Assert
    expect([tokens.getAccessToken(), tokens.getRefreshToken()]).toEqual(['new', 'r-new']);
  });

  it('performs one request when refresh is called concurrently', async () => {
    // Arrange
    const auth = mockAuthApi();
    auth.refreshToken.mockResolvedValue(aSession());
    const sut = new TokenRefresher(auth, signedInTokens());

    // Act
    await Promise.all([sut.refresh(), sut.refresh(), sut.refresh()]);

    // Assert
    expect(auth.refreshToken).toHaveBeenCalledTimes(1);
  });

  it('clears the tokens when the server rejects the refresh token', async () => {
    // Arrange
    const auth = mockAuthApi();
    auth.refreshToken.mockRejectedValue(new UnauthorizedError('no'));
    const tokens = signedInTokens();
    const sut = new TokenRefresher(auth, tokens);

    // Act
    await sut.refresh().catch(() => undefined);

    // Assert
    expect(tokens.getRefreshToken()).toBeNull();
  });

  it('keeps the tokens when the refresh fails because of the network', async () => {
    // Arrange
    const auth = mockAuthApi();
    auth.refreshToken.mockRejectedValue(new NetworkError('offline'));
    const tokens = signedInTokens();
    const sut = new TokenRefresher(auth, tokens);

    // Act
    await sut.refresh().catch(() => undefined);

    // Assert
    expect(tokens.getRefreshToken()).toBe('refresh-1');
  });

  it('throws UnauthorizedError when there is no refresh token', async () => {
    // Arrange
    const sut = new TokenRefresher(mockAuthApi(), new TokenStore(new InMemoryRefreshTokenStore()));

    // Act
    const result = sut.refresh();

    // Assert
    await expect(result).rejects.toBeInstanceOf(UnauthorizedError);
  });
});

describe('SessionManager', () => {
  const build = (tokens = new TokenStore(new InMemoryRefreshTokenStore())) => {
    const publicAuth = mockAuthApi();
    const securedAuth = mockAuthApi();
    const refresher = refresherReturning(tokens);
    return { tokens, publicAuth, securedAuth, refresher, sut: new SessionManager(publicAuth, securedAuth, tokens, refresher) };
  };

  it.each([
    ['login', (s: SessionManager) => s.login('alice', 'pw')],
    ['register', (s: SessionManager) => s.register('alice', 'pw')],
  ])('stores the tokens when %s succeeds', async (_method, call) => {
    // Arrange
    const { sut, tokens, publicAuth } = build();
    publicAuth.login.mockResolvedValue(aSession());
    publicAuth.register.mockResolvedValue(aSession());

    // Act
    await call(sut);

    // Assert
    expect(tokens.getAccessToken()).toBe('access-1');
  });

  it('restores the session through the refresher when a refresh token is stored', async () => {
    // Arrange
    const { sut } = build(signedInTokens());

    // Act
    const session = await sut.restore();

    // Assert
    expect(session?.accessToken).toBe('access-2');
  });

  it('returns null when no refresh token is stored', async () => {
    // Arrange
    const { sut } = build();

    // Act
    const session = await sut.restore();

    // Assert
    expect(session).toBeNull();
  });

  it('returns null when restoring fails', async () => {
    // Arrange
    const { sut, refresher } = build(signedInTokens());
    vi.mocked(refresher.refresh).mockRejectedValue(new NetworkError('offline'));

    // Act
    const session = await sut.restore();

    // Assert
    expect(session).toBeNull();
  });

  it('revokes the refresh token and clears the tokens when logging out', async () => {
    // Arrange
    const { sut, tokens, publicAuth } = build(signedInTokens());
    publicAuth.logout.mockResolvedValue(undefined);

    // Act
    await sut.logout();

    // Assert
    expect([publicAuth.logout.mock.calls[0]?.[0], tokens.getRefreshToken()]).toEqual(['refresh-1', null]);
  });

  it('clears the tokens when logging out without a stored token', async () => {
    // Arrange
    const { sut, publicAuth } = build();

    // Act
    await sut.logout();

    // Assert
    expect(publicAuth.logout).not.toHaveBeenCalled();
  });

  it('clears the tokens even when revoking fails during logout', async () => {
    // Arrange
    const { sut, tokens, publicAuth } = build(signedInTokens());
    publicAuth.logout.mockRejectedValue(new NetworkError('offline'));

    // Act
    await sut.logout().catch(() => undefined);

    // Assert
    expect(tokens.getRefreshToken()).toBeNull();
  });

  it('uses the secured client when changing the password', async () => {
    // Arrange
    const { sut, securedAuth } = build();
    securedAuth.changePassword.mockResolvedValue(undefined);

    // Act
    await sut.changePassword('old', 'new');

    // Assert
    expect(securedAuth.changePassword).toHaveBeenCalledWith('old', 'new');
  });

  it('notifies the listener when the session ends', () => {
    // Arrange
    const { sut, tokens } = build();
    const listener = vi.fn();
    sut.onSessionEnded(listener);

    // Act
    tokens.clear();

    // Assert
    expect(listener).toHaveBeenCalledTimes(1);
  });
});
