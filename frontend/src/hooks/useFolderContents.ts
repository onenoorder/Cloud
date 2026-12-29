import { useRootFolder } from './useRootFolder';
import { useFolderQuery } from './useFolderQuery';

export function useFolderContents(requestedFolderId: string | undefined) {
  const root = useRootFolder();
  const folderId = requestedFolderId ?? root.data?.id;
  const query = useFolderQuery(folderId);
  return { folderId, contents: query.data, isLoading: root.isLoading || query.isLoading, error: root.error ?? query.error };
}
