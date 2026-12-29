import { useCallback, useEffect, useSyncExternalStore } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import type { UploadQueue } from '../api/upload/UploadQueue';
import { useApi } from '../state/ApiContext';
import { folderKeys } from './queryKeys';

function useUploadItems(uploads: UploadQueue) {
  const client = useQueryClient();
  const items = useSyncExternalStore(uploads.subscribe, uploads.snapshot);
  useEffect(() => uploads.onCompleted(() => void client.invalidateQueries({ queryKey: folderKeys.all })), [uploads, client]);
  return items;
}

function useUploadControls(uploads: UploadQueue) {
  const cancel = useCallback((id: string) => uploads.cancel(id), [uploads]);
  const clearFinished = useCallback(() => uploads.clearFinished(), [uploads]);
  return { cancel, clearFinished };
}

export function useUpload(folderId: string | undefined) {
  const { uploads } = useApi();
  const items = useUploadItems(uploads);
  const addFiles = useCallback((files: readonly File[]) => (folderId === undefined ? undefined : uploads.enqueue(files, folderId)), [uploads, folderId]);
  const controls = useUploadControls(uploads);
  return { items, addFiles, ...controls };
}
