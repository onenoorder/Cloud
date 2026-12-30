import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useCallback } from 'react';
import { useApi } from '../state/ApiContext';
import { accountKeys } from './accountKeys';
import { useAuth } from './useAuth';

function useAccountQuery() {
  const { session } = useApi();
  const { userName } = useAuth();
  return useQuery({ queryKey: accountKeys.current(userName), queryFn: () => session.getCurrentUser(), enabled: userName !== null, refetchOnWindowFocus: true });
}

export function useAccount() {
  const query = useAccountQuery();
  const client = useQueryClient();
  const refresh = useCallback(() => client.invalidateQueries({ queryKey: accountKeys.all }), [client]);
  return { account: query.data ?? null, isLoading: query.isLoading, error: query.error, refresh };
}
