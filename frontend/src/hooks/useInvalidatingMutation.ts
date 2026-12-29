import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useNotifier } from '../state/NotificationContext';
import { folderKeys } from './queryKeys';

export function useNotifiedMutation<V, R>(action: (variables: V) => Promise<R>, onSuccess?: () => Promise<unknown>) {
  const { notifyError } = useNotifier();
  return useMutation({ mutationFn: action, onError: notifyError, onSuccess });
}

export function useInvalidatingMutation<V, R>(action: (variables: V) => Promise<R>) {
  const client = useQueryClient();
  return useNotifiedMutation(action, () => client.invalidateQueries({ queryKey: folderKeys.all }));
}
