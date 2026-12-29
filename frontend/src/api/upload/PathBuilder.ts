import type { FolderModel } from '../models';

const SEPARATOR = '/';

export class PathBuilder {
  fromFolders(chain: readonly FolderModel[]): string {
    const names = chain.filter((folder) => !folder.isRoot).map((folder) => folder.name);
    return SEPARATOR + names.join(SEPARATOR);
  }

  join(parentPath: string, name: string): string {
    const base = parentPath.endsWith(SEPARATOR) ? parentPath : parentPath + SEPARATOR;
    return base + name;
  }
}
