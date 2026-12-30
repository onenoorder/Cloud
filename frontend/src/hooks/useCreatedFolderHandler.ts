import { useCallback } from 'react';
import type { FolderModel } from '../api/models';
import type { useBrowserDialogs } from './useBrowserDialogs';
import type { useSelection } from './useSelection';

type Dialogs = ReturnType<typeof useBrowserDialogs>;
type Selection = ReturnType<typeof useSelection>;

const selectWhenVisible = (folder: FolderModel, folderId: string | undefined, select: Selection['select']): void => {
  if (folder.parentId === folderId) {
    select(folder.id);
  }
};

export function useCreatedFolderHandler(folderId: string | undefined, dialogs: Dialogs, selection: Selection) {
  const { close } = dialogs;
  const { select } = selection;
  return useCallback((folder: FolderModel) => {
    close();
    selectWhenVisible(folder, folderId, select);
  }, [close, select, folderId]);
}
