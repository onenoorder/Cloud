import { useState } from 'react';
import { useAsyncSubmit } from './useAsyncSubmit';

export type CredentialsSubmit = (userName: string, password: string) => Promise<void>;

export function useAuthForm(submit: CredentialsSubmit) {
  const [userName, setUserName] = useState('');
  const [password, setPassword] = useState('');
  const state = useAsyncSubmit(() => submit(userName, password));
  return { userName, setUserName, password, setPassword, ...state };
}
