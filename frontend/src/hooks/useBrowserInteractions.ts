import type { BrowserItem } from './browserItems';
import { useBrowserDialogs } from './useBrowserDialogs';
import { useCreatedFolderHandler } from './useCreatedFolderHandler';
import { useItemMenu } from './useItemMenu';
import { useRowHandlers } from './useRowHandlers';
import { useSelection } from './useSelection';

export function useBrowserInteractions(folderId: string | undefined, items: readonly BrowserItem[]) {
  const selection = useSelection(folderId);
  const dialogs = useBrowserDialogs();
  const menu = useItemMenu(dialogs);
  const handlers = useRowHandlers(selection, dialogs, items);
  return { selection, dialogs, menu, onCreated: useCreatedFolderHandler(folderId, dialogs, selection), ...handlers };
}
