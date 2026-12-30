import type { FolderApi } from '../contracts';
import { pathKey } from './folderUploadTypes';
import type { FolderPath } from './folderUploadTypes';

export class FolderPathEnsurer {
  private readonly resolved = new Map<string, Promise<string>>();

  constructor(private readonly folders: Pick<FolderApi, 'ensurePath'>) {}

  ensure(rootId: string, path: FolderPath): Promise<string> {
    return path.length === 0 ? Promise.resolve(rootId) : this.cached(rootId, path);
  }

  private cached(rootId: string, path: FolderPath): Promise<string> {
    const key = pathKey(path);
    const pending = this.resolved.get(key) ?? this.request(rootId, path, key);
    this.resolved.set(key, pending);
    return pending;
  }

  private request(rootId: string, path: FolderPath, key: string): Promise<string> {
    return this.folders
      .ensurePath(rootId, path)
      .then((folder) => folder.id)
      .catch((error: unknown) => this.forget(key, error));
  }

  private forget(key: string, error: unknown): never {
    this.resolved.delete(key);
    throw error;
  }
}
