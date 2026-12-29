import { useState } from 'react';
import type { FormEvent } from 'react';
import { errorMessageOf } from '../errors/ErrorMessageResolver';

type SetError = (message: string | null) => void;
type SetPending = (pending: boolean) => void;

function runAction(action: () => Promise<void>, onSuccess: () => void, setError: SetError, setPending: SetPending): void {
  setPending(true);
  setError(null);
  action()
    .then(onSuccess, (error: unknown) => setError(errorMessageOf(error)))
    .finally(() => setPending(false));
}

export function useAsyncSubmit(action: () => Promise<void>, onSuccess: () => void = () => undefined) {
  const [error, setError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const onSubmit = (event: FormEvent) => {
    event.preventDefault();
    runAction(action, onSuccess, setError, setPending);
  };
  return { error, pending, onSubmit };
}
