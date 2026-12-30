import { useAccount } from './useAccount';
import { useAuth } from './useAuth';

export function useForcedPasswordChange() {
  const { changePassword } = useAuth();
  const { refresh } = useAccount();
  const change = async (current: string, next: string) => {
    await changePassword(current, next);
    await refresh();
  };
  return change;
}
