import { useMutation, useQueryClient } from '@tanstack/react-query';
import type { FolderModel } from '../api/models';
import { errorMessageOf } from '../errors/ErrorMessageResolver';
import { useApi } from '../state/ApiContext';
import { folderKeys } from './queryKeys';

interface CreateFolderVariables {
  readonly parentId: string;
  readonly name: string;
}

function useCreateFolderMutation(onCreated: (folder: FolderModel) => void) {
  const { folders } = useApi();
  const client = useQueryClient();
  const refreshThen = async (folder: FolderModel) => {
    await client.invalidateQueries({ queryKey: folderKeys.all });
    onCreated(folder);
  };
  return useMutation({ mutationFn: (v: CreateFolderVariables) => folders.create(v.parentId, v.name), onSuccess: refreshThen });
}

export function useCreateFolder(onCreated: (folder: FolderModel) => void) {
  const mutation = useCreateFolderMutation(onCreated);
  const submit = (parentId: string, name: string) => mutation.mutate({ parentId, name });
  return { submit, pending: mutation.isPending, error: mutation.error === null ? null : errorMessageOf(mutation.error) };
}
