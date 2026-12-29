import { useQuery } from '@tanstack/react-query';
import { useApi } from '../state/ApiContext';
import { folderKeys } from './queryKeys';

export function useFolderQuery(folderId: string | undefined) {
  const { folders } = useApi();
  return useQuery({ queryKey: folderKeys.contents(folderId ?? ''), queryFn: () => folders.list(folderId ?? ''), enabled: folderId !== undefined });
}
