import type { Unsubscribe } from './Subject';
import type { AuthApi } from './contracts';
import type { AuthSession, CurrentUserModel } from './models';
import type { SessionRefresher } from './TokenRefresher';
import { TokenStore } from './TokenStore';

export class SessionManager {
  constructor(
    private readonly publicAuth: AuthApi,
    private readonly securedAuth: AuthApi,
    private readonly tokens: TokenStore,
    private readonly refresher: SessionRefresher,
  ) {}

  login(userName: string, password: string): Promise<AuthSession> {
    return this.adopt(this.publicAuth.login(userName, password));
  }

  register(userName: string, password: string): Promise<AuthSession> {
    return this.adopt(this.publicAuth.register(userName, password));
  }

  restore(): Promise<AuthSession | null> {
    const hasSession = this.tokens.getRefreshToken() !== null;
    return hasSession ? this.refresher.refresh().catch(() => null) : Promise.resolve(null);
  }

  async logout(): Promise<void> {
    try {
      await this.revokeStoredToken();
    } finally {
      this.tokens.clear();
    }
  }

  changePassword(currentPassword: string, newPassword: string): Promise<void> {
    return this.securedAuth.changePassword(currentPassword, newPassword);
  }

  getCurrentUser(): Promise<CurrentUserModel> {
    return this.securedAuth.getCurrentUser();
  }

  onSessionEnded(listener: () => void): Unsubscribe {
    return this.tokens.onCleared(listener);
  }

  private async adopt(pending: Promise<AuthSession>): Promise<AuthSession> {
    const session = await pending;
    this.tokens.accept(session);
    return session;
  }

  private async revokeStoredToken(): Promise<void> {
    const token = this.tokens.getRefreshToken();
    await (token === null ? Promise.resolve() : this.publicAuth.logout(token));
  }
}
