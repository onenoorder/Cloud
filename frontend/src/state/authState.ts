import type { AuthSession } from '../api/models';

export type AuthStatus = 'loading' | 'authenticated' | 'anonymous';

export interface AuthState {
  readonly status: AuthStatus;
  readonly userName: string | null;
}

export type SetAuthState = (state: AuthState) => void;

export const LOADING_STATE: AuthState = { status: 'loading', userName: null };
export const ANONYMOUS_STATE: AuthState = { status: 'anonymous', userName: null };

export const stateOf = (session: AuthSession | null): AuthState =>
  session === null ? ANONYMOUS_STATE : { status: 'authenticated', userName: session.userName };
