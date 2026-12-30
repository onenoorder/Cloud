import { useCallback, useEffect, useSyncExternalStore } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import type { UploadQueue } from '../api/upload/UploadQueue';
import type { UploadProgress } from '../api/upload/uploadTypes';
import { useApi } from '../state/ApiContext';
import { useAutoDismiss } from './useAutoDismiss';
import { folderKeys } from './queryKeys';

const isActive = (item: UploadProgress): boolean => item.status === 'queued' || item.status === 'uploading';

function useUploadItems(uploads: UploadQueue) {
  const client = useQueryClient();
  const items = useSyncExternalStore(uploads.subscribe, uploads.snapshot);
  useEffect(() => uploads.onCompleted(() => void client.invalidateQueries({ queryKey: folderKeys.all })), [uploads, client]);
  return items;
}

function useUploadControls(uploads: UploadQueue, items: readonly UploadProgress[]) {
  const cancel = useCallback((id: string) => uploads.cancel(id), [uploads]);
  const clearFinished = useCallback(() => uploads.clearFinished(), [uploads]);
  useAutoDismiss(items.length > 0 && !items.some(isActive), clearFinished);
  return { cancel, clearFinished };
}

export function useUpload(folderId: string | undefined) {
  const { uploads } = useApi();
  const items = useUploadItems(uploads);
  const addFiles = useCallback((files: readonly File[]) => (folderId === undefined ? undefined : uploads.enqueue(files, folderId)), [uploads, folderId]);
  return { items, addFiles, ...useUploadControls(uploads, items) };
}
