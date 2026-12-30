import type { Client } from '@connectrpc/connect';
import type { AuthService } from '../gen/auth_pb';
import { ApiCallGuard } from './ApiCallGuard';
import type { AuthApi } from './contracts';
import { AuthSessionMapper, CurrentUserMapper } from './mappers';
import type { AuthSession, CurrentUserModel } from './models';

export class AuthApiClient implements AuthApi {
  constructor(
    private readonly client: Client<typeof AuthService>,
    private readonly guard: ApiCallGuard,
    private readonly mapper: AuthSessionMapper,
    private readonly currentUsers: CurrentUserMapper = new CurrentUserMapper(),
  ) {}

  login(userName: string, password: string): Promise<AuthSession> {
    return this.guard.run(async () => this.mapper.toModel(await this.client.login({ userName, password })));
  }

  register(userName: string, password: string): Promise<AuthSession> {
    return this.guard.run(async () => this.mapper.toModel(await this.client.register({ userName, password })));
  }

  refreshToken(refreshToken: string): Promise<AuthSession> {
    return this.guard.run(async () => this.mapper.toModel(await this.client.refreshToken({ refreshToken })));
  }

  getCurrentUser(): Promise<CurrentUserModel> {
    return this.guard.run(async () => this.currentUsers.toModel(await this.client.getCurrentUser({})));
  }

  async logout(refreshToken: string): Promise<void> {
    await this.guard.run(() => this.client.logout({ refreshToken }));
  }

  async changePassword(currentPassword: string, newPassword: string): Promise<void> {
    await this.guard.run(() => this.client.changePassword({ currentPassword, newPassword }));
  }
}
