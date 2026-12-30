import { useAccount } from './useAccount';

export function useStorageApproval(): boolean {
  const { account } = useAccount();
  return account?.storageApproved ?? false;
}
