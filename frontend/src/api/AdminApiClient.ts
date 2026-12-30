import type { Client } from '@connectrpc/connect';
import type { AdminService } from '../gen/admin_pb';
import { ApiCallGuard } from './ApiCallGuard';
import type { AdminApi } from './contracts';
import { UserSummaryMapper } from './mappers';
import type { UserSummaryModel } from './models';

export class AdminApiClient implements AdminApi {
  constructor(
    private readonly client: Client<typeof AdminService>,
    private readonly guard: ApiCallGuard,
    private readonly mapper: UserSummaryMapper,
  ) {}

  listUsers(): Promise<readonly UserSummaryModel[]> {
    return this.guard.run(async () => (await this.client.listUsers({})).users.map((user) => this.mapper.toModel(user)));
  }

  setStorageAccess(userId: string, approved: boolean): Promise<UserSummaryModel> {
    return this.guard.run(async () => this.mapper.toModel(await this.client.setStorageAccess({ userId, approved })));
  }

  setQuota(userId: string, quotaBytes: number): Promise<UserSummaryModel> {
    return this.guard.run(async () => this.mapper.toModel(await this.client.setQuota({ userId, quotaBytes: BigInt(quotaBytes) })));
  }

  async deleteUser(userId: string): Promise<void> {
    await this.guard.run(() => this.client.deleteUser({ userId }));
  }
}
