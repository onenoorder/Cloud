import { ItemActionRouter } from './ItemActionRouter';
import { useDownload } from './useDownload';
import { useFolderActions } from './useFolderActions';

export function useItemActions(): ItemActionRouter {
  const actions = useFolderActions();
  const download = useDownload();
  return new ItemActionRouter(actions, (fileId) => download.mutate(fileId));
}
