import { useApi } from '../state/ApiContext';
import { useInvalidatingMutation } from './useInvalidatingMutation';

export interface RenameVariables {
  readonly id: string;
  readonly newName: string;
}

export interface MoveVariables {
  readonly id: string;
  readonly targetId: string;
}

export interface CreateFolderVariables {
  readonly parentId: string;
  readonly name: string;
}

function useFolderMutations() {
  const { folders } = useApi();
  const createFolder = useInvalidatingMutation<CreateFolderVariables, unknown>((v) => folders.create(v.parentId, v.name));
  const renameFolder = useInvalidatingMutation<RenameVariables, unknown>((v) => folders.rename(v.id, v.newName));
  const moveFolder = useInvalidatingMutation<MoveVariables, unknown>((v) => folders.move(v.id, v.targetId));
  return { createFolder, renameFolder, moveFolder };
}

function useFileMutations() {
  const { files } = useApi();
  const renameFile = useInvalidatingMutation<RenameVariables, unknown>((v) => files.rename(v.id, v.newName));
  const moveFile = useInvalidatingMutation<MoveVariables, unknown>((v) => files.move(v.id, v.targetId));
  return { renameFile, moveFile };
}

function useDeleteMutations() {
  const { folders, files } = useApi();
  const deleteFolder = useInvalidatingMutation<string, unknown>((id) => folders.remove(id));
  const deleteFile = useInvalidatingMutation<string, unknown>((id) => files.remove(id));
  return { deleteFolder, deleteFile };
}

export function useFolderActions() {
  const folderMutations = useFolderMutations();
  const fileMutations = useFileMutations();
  const deleteMutations = useDeleteMutations();
  return { ...folderMutations, ...fileMutations, ...deleteMutations };
}
