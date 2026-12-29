import type { BrowserItem } from './browserItems';
import type { useFolderActions } from './useFolderActions';

type Actions = ReturnType<typeof useFolderActions>;
type Done = () => void;

const pick = <T>(item: BrowserItem, forFolder: T, forFile: T): T => (item.kind === 'folder' ? forFolder : forFile);

export class ItemActionRouter {
  constructor(
    private readonly actions: Actions,
    private readonly downloadFile: (fileId: string) => void,
  ) {}

  rename(item: BrowserItem, newName: string, onDone: Done): void {
    pick(item, this.actions.renameFolder, this.actions.renameFile).mutate({ id: item.id, newName }, { onSuccess: onDone });
  }

  move(item: BrowserItem, targetId: string, onDone: Done): void {
    pick(item, this.actions.moveFolder, this.actions.moveFile).mutate({ id: item.id, targetId }, { onSuccess: onDone });
  }

  remove(items: readonly BrowserItem[], onDone: Done): void {
    items.forEach((item) => pick(item, this.actions.deleteFolder, this.actions.deleteFile).mutate(item.id));
    onDone();
  }

  download(item: BrowserItem): void {
    this.downloadFile(item.id);
  }

  createFolder(parentId: string, name: string, onDone: Done): void {
    this.actions.createFolder.mutate({ parentId, name }, { onSuccess: onDone });
  }
}
