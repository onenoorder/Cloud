import { useState } from 'react';
import type { UserSummaryModel } from '../api/models';
import { useAdminActions } from './useAdminActions';
import { useAdminUsers } from './useAdminUsers';

type Actions = ReturnType<typeof useAdminActions>;

function useAdminHandlers(actions: Actions, clearTarget: () => void, clearQuotaTarget: () => void) {
  const toggle = (user: UserSummaryModel, approved: boolean) => actions.setStorageAccess.mutate({ userId: user.id, approved });
  const remove = (user: UserSummaryModel) => actions.deleteUser.mutate(user.id, { onSuccess: clearTarget });
  const saveQuota = (user: UserSummaryModel, quotaBytes: number) => actions.setQuota.mutate({ userId: user.id, quotaBytes }, { onSuccess: clearQuotaTarget });
  return { toggle, remove, saveQuota };
}

function useTarget() {
  const [target, setTarget] = useState<UserSummaryModel | null>(null);
  const clear = () => setTarget(null);
  return { target, setTarget, clear };
}

export function useAdminPage() {
  const users = useAdminUsers();
  const deletion = useTarget();
  const quota = useTarget();
  const handlers = useAdminHandlers(useAdminActions(), deletion.clear, quota.clear);
  return { users, target: deletion.target, setTarget: deletion.setTarget, clearTarget: deletion.clear, quotaTarget: quota.target, setQuotaTarget: quota.setTarget, clearQuotaTarget: quota.clear, ...handlers };
}
