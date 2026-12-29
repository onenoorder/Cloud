import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useCallback } from 'react';
import { FolderPathResolver } from '../api/FolderPathResolver';
import type { FolderModel } from '../api/models';
import { useApi } from '../state/ApiContext';
import { folderKeys } from './queryKeys';

const PATH_STALE_MS = 30_000;

function useFolderFetcher(): (folderId: string) => Promise<FolderModel> {
  const { folders } = useApi();
  const client = useQueryClient();
  return useCallback(
    async (id: string) => (await client.fetchQuery({ queryKey: folderKeys.contents(id), queryFn: () => folders.list(id), staleTime: PATH_STALE_MS })).folder,
    [client, folders],
  );
}

export function useFolderPath(folderId: string | undefined) {
  const fetchFolder = useFolderFetcher();
  return useQuery({
    queryKey: folderKeys.path(folderId ?? ''),
    queryFn: () => new FolderPathResolver(fetchFolder).resolve(folderId ?? ''),
    enabled: folderId !== undefined,
  });
}
