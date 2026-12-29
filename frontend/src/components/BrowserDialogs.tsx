import type { ReactNode } from 'react';
import type { BrowserItem } from '../hooks/browserItems';
import type { DialogState } from '../hooks/useBrowserDialogs';
import { useItemActions } from '../hooks/useItemActions';
import { ConfirmDialog } from './ConfirmDialog';
import { FolderPickerDialog } from './FolderPickerDialog';
import { NameDialog } from './NameDialog';

export interface BrowserDialogsProps {
  readonly dialog: DialogState;
  readonly folderId: string | undefined;
  readonly onClose: () => void;
  readonly onDeleted: () => void;
}

const deleteMessage = (items: readonly BrowserItem[]): string =>
  items.length === 1 ? `Delete "${items[0]?.name}"? This cannot be undone.` : `Delete ${items.length} items? This cannot be undone.`;

export function BrowserDialogs({ dialog, folderId, onClose, onDeleted }: BrowserDialogsProps) {
  const actions = useItemActions();
  const done = () => onClose();
  const views: { [K in DialogState['type']]: (state: Extract<DialogState, { type: K }>) => ReactNode } = {
    none: () => null,
    create: () => (
      <NameDialog title="New folder" confirmLabel="Create" onClose={onClose} onSubmit={(name) => actions.createFolder(folderId ?? '', name, done)} />
    ),
    rename: ({ item }) => (
      <NameDialog title={`Rename ${item.name}`} confirmLabel="Rename" initialValue={item.name} onClose={onClose} onSubmit={(name) => actions.rename(item, name, done)} />
    ),
    move: ({ item }) => (
      <FolderPickerDialog title={`Move ${item.name}`} excludeId={item.kind === 'folder' ? item.id : undefined} onClose={onClose} onPick={(id) => actions.move(item, id, done)} />
    ),
    delete: ({ items }) => (
      <ConfirmDialog title="Delete" message={deleteMessage(items)} confirmLabel="Delete" onClose={onClose} onConfirm={() => actions.remove(items, onDeleted)} />
    ),
  };
  return <>{(views[dialog.type] as (state: DialogState) => ReactNode)(dialog)}</>;
}
