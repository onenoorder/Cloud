import { useCallback, useMemo } from 'react';
import { FolderPickerSupport } from '../api/upload/FolderPickerSupport';
import { FolderTreeReader } from '../api/upload/FolderTreeReader';
import type { FolderTree } from '../api/upload/folderUploadTypes';
import { useNotifier } from '../state/NotificationContext';
import { useFolderUpload } from './useFolderUpload';
import { useUpload } from './useUpload';

export interface UploadEntry {
  readonly enabled: boolean;
  readonly folderSupported: boolean;
  addFiles(files: readonly File[]): void;
  addFolderFiles(files: readonly File[]): void;
  addDrop(transfer: DataTransfer): void;
}

const reader = new FolderTreeReader();

const whenEnabled =
  <A>(enabled: boolean, action: (argument: A) => void) =>
  (argument: A): void => {
    if (enabled) {
      action(argument);
    }
  };

interface EntryHandlers {
  readonly addFiles: (files: readonly File[]) => void;
  readonly addFolderFiles: (files: readonly File[]) => void;
  readonly addDrop: (transfer: DataTransfer) => void;
}

const buildEntry = (enabled: boolean, folderSupported: boolean, handlers: EntryHandlers): UploadEntry => ({
  enabled,
  folderSupported,
  addFiles: whenEnabled(enabled, handlers.addFiles),
  addFolderFiles: whenEnabled(enabled, handlers.addFolderFiles),
  addDrop: whenEnabled(enabled, handlers.addDrop),
});

function useDropRouter(addFiles: (files: readonly File[]) => void, addTree: (tree: FolderTree) => void) {
  const { notifyError } = useNotifier();
  const route = useCallback((tree: FolderTree) => (tree.dirs.length === 0 ? addFiles(tree.files.map((entry) => entry.file)) : addTree(tree)), [addFiles, addTree]);
  return useCallback((transfer: DataTransfer) => void reader.fromDataTransfer(transfer).then(route).catch(notifyError), [route, notifyError]);
}

function useEntryPoints(addFiles: (files: readonly File[]) => void, addTree: (tree: FolderTree) => void, enabled: boolean): UploadEntry {
  const addDrop = useDropRouter(addFiles, addTree);
  const folderSupported = useMemo(() => new FolderPickerSupport().isSupported(document), []);
  const addFolderFiles = useCallback((files: readonly File[]) => addTree(reader.fromFileList(files)), [addTree]);
  return useMemo(() => buildEntry(enabled, folderSupported, { addFiles, addFolderFiles, addDrop }), [enabled, folderSupported, addFiles, addFolderFiles, addDrop]);
}

export function useUploadEntry(folderId: string | undefined, canStore: boolean) {
  const upload = useUpload(folderId);
  const folderUpload = useFolderUpload(folderId);
  const entry = useEntryPoints(upload.addFiles, folderUpload.addTree, folderId !== undefined && canStore);
  return { upload, folderUpload, entry };
}
