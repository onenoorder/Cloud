import { useEffect } from 'react';

export const AUTO_DISMISS_MS = 10_000;

export function useAutoDismiss(finished: boolean, dismiss: () => void, delayMs: number = AUTO_DISMISS_MS): void {
  useEffect(() => {
    const timer = finished ? setTimeout(dismiss, delayMs) : undefined;
    return () => clearTimeout(timer);
  }, [finished, dismiss, delayMs]);
}
