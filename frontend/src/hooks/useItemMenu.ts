import { useState } from 'react';
import type { BrowserItem, MenuTarget } from './browserItems';
import type { useBrowserDialogs } from './useBrowserDialogs';
import { useItemActions } from './useItemActions';

type Dialogs = ReturnType<typeof useBrowserDialogs>;

const menuActions = (dialogs: Dialogs, download: (item: BrowserItem) => void) => ({
  onNewFolder: (item: BrowserItem) => dialogs.open({ type: 'create', parentId: item.id }),
  onRename: (item: BrowserItem) => dialogs.open({ type: 'rename', item }),
  onMove: (item: BrowserItem) => dialogs.open({ type: 'move', item }),
  onDelete: (item: BrowserItem) => dialogs.open({ type: 'delete', items: [item] }),
  onDownload: download,
});

export function useItemMenu(dialogs: Dialogs) {
  const [target, setTarget] = useState<MenuTarget | null>(null);
  const actions = useItemActions();
  const open = (item: BrowserItem, anchor: HTMLElement) => setTarget({ item, anchor });
  return { target, open, close: () => setTarget(null), ...menuActions(dialogs, (item) => actions.download(item)) };
}
