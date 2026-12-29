import { createContext, useCallback, useContext, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import Alert from '@mui/material/Alert';
import Snackbar from '@mui/material/Snackbar';
import { errorMessageOf } from '../errors/ErrorMessageResolver';
import { requireContext } from './requireContext';

export type NotificationSeverity = 'success' | 'error' | 'info';

export interface Notifier {
  notify(message: string, severity?: NotificationSeverity): void;
  notifyError(error: unknown): void;
}

interface Notification {
  readonly message: string;
  readonly severity: NotificationSeverity;
}

const NotificationContext = createContext<Notifier | null>(null);

function useNotifierState(setCurrent: (notification: Notification | null) => void): Notifier {
  const notify = useCallback((message: string, severity: NotificationSeverity = 'info') => setCurrent({ message, severity }), [setCurrent]);
  const notifyError = useCallback((error: unknown) => notify(errorMessageOf(error), 'error'), [notify]);
  return useMemo(() => ({ notify, notifyError }), [notify, notifyError]);
}

export function NotificationProvider({ children }: { readonly children: ReactNode }) {
  const [current, setCurrent] = useState<Notification | null>(null);
  const notifier = useNotifierState(setCurrent);
  return (
    <NotificationContext.Provider value={notifier}>
      {children}
      <Snackbar open={current !== null} autoHideDuration={6000} onClose={() => setCurrent(null)}>
        <Alert severity={current?.severity ?? 'info'} variant="filled" onClose={() => setCurrent(null)}>
          {current?.message}
        </Alert>
      </Snackbar>
    </NotificationContext.Provider>
  );
}

export function useNotifier(): Notifier {
  return requireContext(useContext(NotificationContext), 'NotificationProvider');
}
