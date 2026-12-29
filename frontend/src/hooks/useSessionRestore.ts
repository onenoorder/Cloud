import { useEffect } from 'react';
import type { SessionManager } from '../api/SessionManager';
import { ANONYMOUS_STATE, stateOf } from '../state/authState';
import type { SetAuthState } from '../state/authState';

export function useSessionRestore(session: SessionManager, setState: SetAuthState): void {
  useEffect(() => {
    void session.restore().then((restored) => setState(stateOf(restored)));
    return session.onSessionEnded(() => setState(ANONYMOUS_STATE));
  }, [session, setState]);
}
