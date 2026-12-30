import { useBrowserInteractions } from './useBrowserInteractions';
import { useBrowserView } from './useBrowserView';
import { useStorageApproval } from './useStorageApproval';
import { useUploadEntry } from './useUploadEntry';

export function useBrowserPage() {
  const view = useBrowserView();
  const approved = useStorageApproval();
  const uploads = useUploadEntry(view.folderId, approved);
  const ui = useBrowserInteractions(view.folderId, view.items);
  return { view, approved, ...uploads, ui, newFolder: () => ui.dialogs.open({ type: 'create' }) };
}
