import { UnknownApiError } from '../../errors/EpicCloudError';
import { EMPTY_TREE, pathKey } from './folderUploadTypes';
import type { FolderPath, FolderTree } from './folderUploadTypes';

const PATH_SEPARATOR = '/';

const mergeTrees = (trees: readonly FolderTree[]): FolderTree => ({
  dirs: trees.flatMap((tree) => tree.dirs),
  files: trees.flatMap((tree) => tree.files),
});

const withPrefixes = (path: FolderPath): readonly FolderPath[] => path.map((_, index) => path.slice(0, index + 1));

const uniquePaths = (paths: readonly FolderPath[]): readonly FolderPath[] => [...new Map(paths.map((path) => [pathKey(path), path])).values()];

export class FolderTreeReader {
  fromFileList(files: readonly File[]): FolderTree {
    const placed = files.map((file) => ({ dir: this.directoryOf(file), file }));
    return { dirs: uniquePaths(placed.flatMap((entry) => withPrefixes(entry.dir))), files: placed };
  }

  async fromEntries(entries: readonly FileSystemEntry[]): Promise<FolderTree> {
    const trees = await Promise.all(entries.map((entry) => this.walk(entry, [])));
    return mergeTrees(trees);
  }

  fromDataTransfer(transfer: DataTransfer): Promise<FolderTree> {
    const entries = Array.from(transfer.items ?? []).map((item) => item.webkitGetAsEntry?.() ?? null);
    const known = entries.filter((entry): entry is FileSystemEntry => entry !== null);
    return known.length === 0 ? Promise.resolve(this.fromFileList(Array.from(transfer.files))) : this.fromEntries(known);
  }

  private directoryOf(file: File): FolderPath {
    return (file.webkitRelativePath ?? '').split(PATH_SEPARATOR).slice(0, -1);
  }

  private walk(entry: FileSystemEntry, parent: FolderPath): Promise<FolderTree> {
    return entry.isDirectory ? this.walkDirectory(entry as FileSystemDirectoryEntry, parent) : this.readFile(entry as FileSystemFileEntry, parent);
  }

  private async walkDirectory(entry: FileSystemDirectoryEntry, parent: FolderPath): Promise<FolderTree> {
    const path = [...parent, entry.name];
    const children = await this.readAll(entry.createReader());
    const trees = await Promise.all(children.map((child) => this.walk(child, path)));
    return mergeTrees([{ ...EMPTY_TREE, dirs: [path] }, ...trees]);
  }

  private async readFile(entry: FileSystemFileEntry, dir: FolderPath): Promise<FolderTree> {
    const file = await new Promise<File>((resolve, reject) => entry.file(resolve, (cause) => reject(this.unreadable(cause))));
    return { dirs: [], files: [{ dir, file }] };
  }

  private async readAll(reader: FileSystemDirectoryReader): Promise<readonly FileSystemEntry[]> {
    const batch = await new Promise<FileSystemEntry[]>((resolve, reject) => reader.readEntries(resolve, (cause) => reject(this.unreadable(cause))));
    return batch.length === 0 ? [] : [...batch, ...(await this.readAll(reader))];
  }

  private unreadable(cause: unknown): UnknownApiError {
    return new UnknownApiError('The dropped folder could not be read.', { cause });
  }
}
