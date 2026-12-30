import { useQueryClient } from '@tanstack/react-query';
import { useApi } from '../state/ApiContext';
import { adminKeys } from './accountKeys';
import { useNotifiedMutation } from './useInvalidatingMutation';

export interface StorageAccessVariables {
  readonly userId: string;
  readonly approved: boolean;
}

export interface QuotaVariables {
  readonly userId: string;
  readonly quotaBytes: number;
}

function useUsersMutation<V>(action: (variables: V) => Promise<unknown>) {
  const client = useQueryClient();
  return useNotifiedMutation(action, () => client.invalidateQueries({ queryKey: adminKeys.users }));
}

export function useAdminActions() {
  const { admin } = useApi();
  const setStorageAccess = useUsersMutation<StorageAccessVariables>((v) => admin.setStorageAccess(v.userId, v.approved));
  const setQuota = useUsersMutation<QuotaVariables>((v) => admin.setQuota(v.userId, v.quotaBytes));
  const deleteUser = useUsersMutation<string>((userId) => admin.deleteUser(userId));
  return { setStorageAccess, setQuota, deleteUser };
}
