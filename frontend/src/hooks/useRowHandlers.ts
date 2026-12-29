import { useNavigate } from 'react-router-dom';
import type { BrowserItem } from './browserItems';
import type { useBrowserDialogs } from './useBrowserDialogs';
import { useFolderRoute } from './useFolderRoute';
import type { useSelection } from './useSelection';

export function useRowHandlers(selection: ReturnType<typeof useSelection>, dialogs: ReturnType<typeof useBrowserDialogs>, items: readonly BrowserItem[]) {
  const route = useFolderRoute(useNavigate());
  const onPrimary = (item: BrowserItem) => (item.kind === 'folder' ? route.openFolder(item.id) : selection.toggle(item.id));
  const deleteSelected = () => dialogs.open({ type: 'delete', items: items.filter((item) => selection.selected.has(item.id)) });
  return { route, onPrimary, deleteSelected };
}
