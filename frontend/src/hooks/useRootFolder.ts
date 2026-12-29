import { useQuery } from '@tanstack/react-query';
import { useApi } from '../state/ApiContext';
import { folderKeys } from './queryKeys';

export function useRootFolder() {
  const { folders } = useApi();
  return useQuery({ queryKey: folderKeys.root, queryFn: () => folders.getRoot() });
}
