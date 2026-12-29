import type { FolderModel } from './models';

export type FolderFetcher = (folderId: string) => Promise<FolderModel>;

export class FolderPathResolver {
  constructor(private readonly fetchFolder: FolderFetcher) {}

  async resolve(folderId: string): Promise<readonly FolderModel[]> {
    const folder = await this.fetchFolder(folderId);
    const ancestors = await this.resolveParent(folder.parentId);
    return [...ancestors, folder];
  }

  private resolveParent(parentId: string | null): Promise<readonly FolderModel[]> {
    return parentId === null ? Promise.resolve([]) : this.resolve(parentId);
  }
}
