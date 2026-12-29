import { UnauthorizedError } from '../errors/EpicCloudError';
import type { AuthApi } from './contracts';
import { SingleFlight } from './SingleFlight';
import { TokenStore } from './TokenStore';
import type { AuthSession } from './models';

export interface SessionRefresher {
  refresh(): Promise<AuthSession>;
}

export class TokenRefresher implements SessionRefresher {
  private readonly flight = new SingleFlight<AuthSession>();

  constructor(
    private readonly auth: AuthApi,
    private readonly tokens: TokenStore,
  ) {}

  refresh(): Promise<AuthSession> {
    return this.flight.run(() => this.exchange());
  }

  private async exchange(): Promise<AuthSession> {
    const session = await this.requestNewSession();
    this.tokens.accept(session);
    return session;
  }

  private async requestNewSession(): Promise<AuthSession> {
    const token = this.requireRefreshToken();
    return this.auth.refreshToken(token).catch((error: unknown) => this.rejectRefresh(error));
  }

  private async rejectRefresh(error: unknown): Promise<never> {
    this.discardWhenRejected(error);
    throw error;
  }

  private requireRefreshToken(): string {
    const token = this.tokens.getRefreshToken();
    if (token === null) {
      throw new UnauthorizedError('Please sign in again.');
    }
    return token;
  }

  private discardWhenRejected(error: unknown): void {
    if (error instanceof UnauthorizedError) {
      this.tokens.clear();
    }
  }
}
