import { useState } from 'react';
import type { PasswordPolicy } from '../api/PasswordPolicy';
import { ValidationError } from '../errors/EpicCloudError';
import { useNotifier } from '../state/NotificationContext';
import { useAsyncSubmit } from './useAsyncSubmit';

type ChangePassword = (current: string, next: string) => Promise<void>;

function useChangePasswordFields() {
  const [current, setCurrent] = useState('');
  const [next, setNext] = useState('');
  const reset = () => {
    setCurrent('');
    setNext('');
  };
  return { current, setCurrent, next, setNext, reset };
}

async function submitChange(change: ChangePassword, policy: PasswordPolicy, current: string, next: string): Promise<void> {
  if (!policy.isAcceptable(next)) {
    throw new ValidationError('The new password is too short.');
  }
  await change(current, next);
}

export function useChangePasswordForm(change: ChangePassword, policy: PasswordPolicy) {
  const fields = useChangePasswordFields();
  const { notify } = useNotifier();
  const onSuccess = () => {
    fields.reset();
    notify('Password changed.', 'success');
  };
  const state = useAsyncSubmit(() => submitChange(change, policy, fields.current, fields.next), onSuccess);
  return { ...fields, ...state };
}
