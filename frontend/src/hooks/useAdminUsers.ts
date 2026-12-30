import { useQuery } from '@tanstack/react-query';
import { useApi } from '../state/ApiContext';
import { adminKeys } from './accountKeys';

export function useAdminUsers() {
  const { admin } = useApi();
  return useQuery({ queryKey: adminKeys.users, queryFn: () => admin.listUsers() });
}
