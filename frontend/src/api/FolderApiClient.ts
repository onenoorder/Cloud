import type { Client } from '@connectrpc/connect';
import type { FolderService } from '../gen/folders_pb';
import { ApiCallGuard } from './ApiCallGuard';
import type { FolderApi } from './contracts';
import { FolderContentsMapper, FolderMapper } from './mappers';
import type { FolderContents, FolderModel } from './models';

export class FolderApiClient implements FolderApi {
  constructor(
    private readonly client: Client<typeof FolderService>,
    private readonly guard: ApiCallGuard,
    private readonly folders: FolderMapper,
    private readonly contents: FolderContentsMapper,
  ) {}

  getRoot(): Promise<FolderModel> {
    return this.guard.run(async () => this.folders.toModel(await this.client.getRoot({})));
  }

  list(folderId: string): Promise<FolderContents> {
    return this.guard.run(async () => this.contents.toModel(await this.client.listFolder({ folderId })));
  }

  create(parentId: string, name: string): Promise<FolderModel> {
    return this.guard.run(async () => this.folders.toModel(await this.client.createFolder({ parentId, name })));
  }

  ensurePath(parentId: string, segments: readonly string[]): Promise<FolderModel> {
    return this.guard.run(async () => this.folders.toModel(await this.client.ensureFolderPath({ parentId, segments: [...segments] })));
  }

  rename(folderId: string, newName: string): Promise<FolderModel> {
    return this.guard.run(async () => this.folders.toModel(await this.client.renameFolder({ folderId, newName })));
  }

  move(folderId: string, newParentId: string): Promise<FolderModel> {
    return this.guard.run(async () => this.folders.toModel(await this.client.moveFolder({ folderId, newParentId })));
  }

  async remove(folderId: string): Promise<void> {
    await this.guard.run(() => this.client.deleteFolder({ folderId }));
  }
}
