import { createContext, useCallback, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import type { SessionManager } from '../api/SessionManager';
import { useSessionRestore } from '../hooks/useSessionRestore';
import { useApi } from './ApiContext';
import { LOADING_STATE, stateOf } from './authState';
import type { AuthState, SetAuthState } from './authState';

export interface AuthContextValue extends AuthState {
  login(userName: string, password: string): Promise<void>;
  register(userName: string, password: string): Promise<void>;
  logout(): Promise<void>;
  changePassword(currentPassword: string, newPassword: string): Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

function useAuthActions(session: SessionManager, state: AuthState, setState: SetAuthState): AuthContextValue {
  const login = useCallback(async (u: string, p: string) => setState(stateOf(await session.login(u, p))), [session, setState]);
  const register = useCallback(async (u: string, p: string) => setState(stateOf(await session.register(u, p))), [session, setState]);
  const logout = useCallback(() => session.logout(), [session]);
  const changePassword = useCallback((c: string, n: string) => session.changePassword(c, n), [session]);
  return useMemo(() => ({ ...state, login, register, logout, changePassword }), [state, login, register, logout, changePassword]);
}

export function AuthProvider({ children }: { readonly children: ReactNode }) {
  const { session } = useApi();
  const [state, setState] = useState<AuthState>(LOADING_STATE);
  useSessionRestore(session, setState);
  const value = useAuthActions(session, state, setState);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
