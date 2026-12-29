import type { FileItemModel, FolderContents, FolderModel } from '../api/models';

export type ItemKind = 'folder' | 'file';

export interface MenuTarget {
  readonly item: BrowserItem;
  readonly anchor: HTMLElement;
}

export interface BrowserItem {
  readonly id: string;
  readonly kind: ItemKind;
  readonly name: string;
  readonly size: number | null;
  readonly modifiedAt: Date | null;
}

export class BrowserItemMapper {
  fromContents(contents: FolderContents): readonly BrowserItem[] {
    return [...contents.folders.map((f) => this.fromFolder(f)), ...contents.files.map((f) => this.fromFile(f))];
  }

  private fromFolder(folder: FolderModel): BrowserItem {
    return { id: folder.id, kind: 'folder', name: folder.name, size: null, modifiedAt: null };
  }

  private fromFile(file: FileItemModel): BrowserItem {
    return { id: file.id, kind: 'file', name: file.name, size: file.size, modifiedAt: file.modifiedAt };
  }
}

export class ItemNameFilter {
  apply(items: readonly BrowserItem[], query: string): readonly BrowserItem[] {
    const needle = query.trim().toLowerCase();
    return items.filter((item) => item.name.toLowerCase().includes(needle));
  }
}
