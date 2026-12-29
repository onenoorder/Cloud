import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import { App } from './App';
import { AppProviders } from './AppProviders';
import { ApiServicesFactory } from './api/ApiServicesFactory';
import { SessionStorageRefreshTokenStore } from './api/TokenStore';
import { createQueryClient } from './state/createQueryClient';

const services = new ApiServicesFactory({
  baseUrl: '/grpc',
  refreshStore: new SessionStorageRefreshTokenStore(window.sessionStorage),
  document,
  createId: () => crypto.randomUUID(),
}).create();

createRoot(document.getElementById('root') as HTMLElement).render(
  <StrictMode>
    <AppProviders services={services} queryClient={createQueryClient()}>
      <BrowserRouter>
        <App />
      </BrowserRouter>
    </AppProviders>
  </StrictMode>,
);
