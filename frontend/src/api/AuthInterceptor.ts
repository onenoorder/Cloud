import { Code, ConnectError } from '@connectrpc/connect';
import type { Interceptor } from '@connectrpc/connect';
import type { SessionRefresher } from './TokenRefresher';
import { TokenStore } from './TokenStore';

type Next = Parameters<Interceptor>[0];
type Request = Parameters<ReturnType<Interceptor>>[0];
type Response = Awaited<ReturnType<ReturnType<Interceptor>>>;

export class AuthInterceptor {
  constructor(
    private readonly tokens: TokenStore,
    private readonly refresher: SessionRefresher,
  ) {}

  readonly interceptor: Interceptor = (next) => (request) => this.handle(next, request);

  private async handle(next: Next, request: Request): Promise<Response> {
    await this.refreshWhenExpiring();
    const sentToken = this.tokens.getAccessToken();
    this.attach(request, sentToken);
    return this.sendWithRetry(next, request, sentToken);
  }

  private async refreshWhenExpiring(): Promise<void> {
    if (this.tokens.isAccessTokenExpiring()) {
      await this.refresher.refresh();
    }
  }

  private attach(request: Request, token: string | null): void {
    if (token !== null) {
      request.header.set('Authorization', `Bearer ${token}`);
    }
  }

  private async sendWithRetry(next: Next, request: Request, sentToken: string | null): Promise<Response> {
    let response: Response;
    try {
      response = await next(request);
    } catch (error) {
      response = await this.recover(next, request, error, sentToken);
    }
    return response;
  }

  private recover(next: Next, request: Request, error: unknown, sentToken: string | null): Promise<Response> {
    const retryable = sentToken !== null && !request.stream && this.isUnauthenticated(error);
    return retryable ? this.refreshAndRetry(next, request) : this.rethrow(error);
  }

  private isUnauthenticated(error: unknown): boolean {
    return ConnectError.from(error).code === Code.Unauthenticated;
  }

  private async refreshAndRetry(next: Next, request: Request): Promise<Response> {
    await this.refresher.refresh();
    this.attach(request, this.tokens.getAccessToken());
    return next(request);
  }

  private async rethrow(error: unknown): Promise<never> {
    throw error;
  }
}
