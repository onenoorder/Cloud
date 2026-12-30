import { useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect } from 'react';
import type { SessionManager } from '../api/SessionManager';
import { useApi } from '../state/ApiContext';
import { ANONYMOUS_STATE, stateOf } from '../state/authState';
import type { SetAuthState } from '../state/authState';

function useClearUserData(): () => void {
  const client = useQueryClient();
  const { uploads, folderUploads } = useApi();
  return useCallback(() => {
    folderUploads.cancel();
    uploads.cancelAll();
    folderUploads.dismiss();
    client.clear();
  }, [client, uploads, folderUploads]);
}

export function useSessionRestore(session: SessionManager, setState: SetAuthState): void {
  const clearUserData = useClearUserData();
  useEffect(() => {
    void session.restore().then((restored) => setState(stateOf(restored)));
    return session.onSessionEnded(() => {
      clearUserData();
      setState(ANONYMOUS_STATE);
    });
  }, [session, setState, clearUserData]);
}
