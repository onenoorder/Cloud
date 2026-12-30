import { useCallback, useState } from 'react';
import type { BrowserItem } from './browserItems';

export type DialogState =
  | { readonly type: 'none' }
  | { readonly type: 'create'; readonly parentId?: string }
  | { readonly type: 'rename'; readonly item: BrowserItem }
  | { readonly type: 'move'; readonly item: BrowserItem }
  | { readonly type: 'delete'; readonly items: readonly BrowserItem[] };

const NONE: DialogState = { type: 'none' };

export function useBrowserDialogs() {
  const [dialog, setDialog] = useState<DialogState>(NONE);
  const open = useCallback((next: DialogState) => setDialog(next), []);
  const close = useCallback(() => setDialog(NONE), []);
  return { dialog, open, close };
}
