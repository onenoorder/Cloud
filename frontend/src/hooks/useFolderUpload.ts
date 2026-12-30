import { useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect, useSyncExternalStore } from 'react';
import type { FolderUploadState, FolderUploadStatus } from '../api/upload/folderUploadTypes';
import type { FolderUploadCoordinator } from '../api/upload/FolderUploadCoordinator';
import { useApi } from '../state/ApiContext';
import { folderKeys } from './queryKeys';
import { useUploadReview } from './useUploadReview';
import { useAutoDismiss } from './useAutoDismiss';

const isCleanFinish = (state: FolderUploadState): boolean => state.status === 'finished' && state.failed.length === 0 && state.stopMessage === null;

function useRefreshOnProgress(status: FolderUploadStatus): void {
  const client = useQueryClient();
  useEffect(() => {
    if (status !== 'idle') {
      void client.invalidateQueries({ queryKey: folderKeys.all });
    }
  }, [status, client]);
}

function useFolderUploadControls(coordinator: FolderUploadCoordinator) {
  const cancel = useCallback(() => coordinator.cancel(), [coordinator]);
  const retry = useCallback(() => void coordinator.retry(), [coordinator]);
  const dismiss = useCallback(() => coordinator.dismiss(), [coordinator]);
  return { cancel, retry, dismiss };
}

function useFolderUploadState(folderUploads: FolderUploadCoordinator) {
  const state = useSyncExternalStore(folderUploads.subscribe, folderUploads.snapshot);
  const controls = useFolderUploadControls(folderUploads);
  useRefreshOnProgress(state.status);
  useAutoDismiss(isCleanFinish(state), controls.dismiss);
  return { state, ...controls };
}

export function useFolderUpload(folderId: string | undefined) {
  const { folderUploads } = useApi();
  const review = useUploadReview(folderUploads, folderId);
  return { ...useFolderUploadState(folderUploads), ...review };
}
