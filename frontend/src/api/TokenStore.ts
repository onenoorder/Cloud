import { Subject } from './Subject';
import type { Unsubscribe } from './Subject';
import type { AuthSession } from './models';

const REFRESH_TOKEN_KEY = 'epiccloud.refreshToken';
const EXPIRY_SKEW_MS = 30_000;

export interface RefreshTokenStore {
  read(): string | null;
  write(token: string): void;
  clear(): void;
}

export class SessionStorageRefreshTokenStore implements RefreshTokenStore {
  constructor(private readonly storage: Storage) {}

  read(): string | null {
    return this.storage.getItem(REFRESH_TOKEN_KEY);
  }

  write(token: string): void {
    this.storage.setItem(REFRESH_TOKEN_KEY, token);
  }

  clear(): void {
    this.storage.removeItem(REFRESH_TOKEN_KEY);
  }
}

export class InMemoryRefreshTokenStore implements RefreshTokenStore {
  private token: string | null = null;

  read(): string | null {
    return this.token;
  }

  write(token: string): void {
    this.token = token;
  }

  clear(): void {
    this.token = null;
  }
}

export class TokenStore {
  private accessToken: string | null = null;
  private expiresAt: Date | null = null;
  private readonly cleared = new Subject<void>();

  constructor(
    private readonly refreshStore: RefreshTokenStore,
    private readonly now: () => number = Date.now,
  ) {}

  accept(session: AuthSession): void {
    this.accessToken = session.accessToken;
    this.expiresAt = session.expiresAt;
    this.refreshStore.write(session.refreshToken);
  }

  getAccessToken(): string | null {
    return this.accessToken;
  }

  getRefreshToken(): string | null {
    return this.refreshStore.read();
  }

  isAccessTokenExpiring(): boolean {
    const expiry = this.expiresAt?.getTime() ?? Number.POSITIVE_INFINITY;
    return this.accessToken !== null && expiry - this.now() < EXPIRY_SKEW_MS;
  }

  clear(): void {
    this.accessToken = null;
    this.expiresAt = null;
    this.refreshStore.clear();
    this.cleared.notify();
  }

  onCleared(listener: () => void): Unsubscribe {
    return this.cleared.subscribe(listener);
  }
}
