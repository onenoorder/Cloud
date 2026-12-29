import { QueryClientProvider } from '@tanstack/react-query';
import type { QueryClient } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import type { ApiServices } from './api/ApiServicesFactory';
import { ApiProvider } from './state/ApiContext';
import { AuthProvider } from './state/AuthContext';
import { ColorModeProvider } from './state/ColorModeContext';
import { NotificationProvider } from './state/NotificationContext';

export interface AppProvidersProps {
  readonly services: ApiServices;
  readonly queryClient: QueryClient;
  readonly children: ReactNode;
}

export function AppProviders({ services, queryClient, children }: AppProvidersProps) {
  return (
    <ApiProvider services={services}>
      <QueryClientProvider client={queryClient}>
        <ColorModeProvider>
          <NotificationProvider>
            <AuthProvider>{children}</AuthProvider>
          </NotificationProvider>
        </ColorModeProvider>
      </QueryClientProvider>
    </ApiProvider>
  );
}
