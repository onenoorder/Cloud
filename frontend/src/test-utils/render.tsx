import { render } from '@testing-library/react';
import { QueryClient } from '@tanstack/react-query';
import { vi } from 'vitest';
import type { Mocked } from 'vitest';
import type { ReactElement, ReactNode } from 'react';
import { MemoryRouter } from 'react-router-dom';
import { AppProviders } from '../AppProviders';
import type { ApiServices } from '../api/ApiServicesFactory';
import type { FileSaver } from '../api/contracts';
import { SessionManager } from '../api/SessionManager';
import { TokenRefresher } from '../api/TokenRefresher';
import { InMemoryRefreshTokenStore, TokenStore } from '../api/TokenStore';
import { UploadQueue } from '../api/upload/UploadQueue';
import { aFile, aFolder, aRootFolder, aSession, mockAuthApi, mockFileApi, mockFolderApi, mockUploadService, someContents } from './fakes';

export interface TestApi {
  readonly auth: ReturnType<typeof mockAuthApi>;
  readonly folders: ReturnType<typeof mockFolderApi>;
  readonly files: ReturnType<typeof mockFileApi>;
  readonly uploadService: ReturnType<typeof mockUploadService>;
  readonly saver: Mocked<FileSaver>;
  readonly store: InMemoryRefreshTokenStore;
  readonly tokens: TokenStore;
  readonly services: ApiServices;
}

export const createTestApi = (): TestApi => {
  const auth = mockAuthApi();
  const folders = mockFolderApi();
  const files = mockFileApi();
  const uploadService = mockUploadService();
  const store = new InMemoryRefreshTokenStore();
  const tokens = new TokenStore(store);
  const saver: Mocked<FileSaver> = { save: vi.fn() };
  const uploads = new UploadQueue(uploadService, () => crypto.randomUUID());
  const session = new SessionManager(auth, auth, tokens, new TokenRefresher(auth, tokens));
  auth.refreshToken.mockResolvedValue(aSession());
  folders.getRoot.mockResolvedValue(aRootFolder());
  folders.list.mockImplementation(async (id) => someContents({ folder: { root: aRootFolder() }[id] ?? aFolder({ id }) }));
  files.download.mockResolvedValue({ file: aFile(), blob: new Blob(['x']) });
  return { auth, folders, files, uploadService, saver, store, tokens, services: { session, folders, files, uploads, saver } };
};

export const createWrapper = (api: TestApi, route = '/') => {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } });
  return function Wrapper({ children }: { readonly children: ReactNode }) {
    return (
      <AppProviders services={api.services} queryClient={queryClient}>
        <MemoryRouter initialEntries={[route]}>{children}</MemoryRouter>
      </AppProviders>
    );
  };
};

const renderWith = (api: TestApi, ui: ReactElement, route: string) => {
  const result = render(ui, { wrapper: createWrapper(api, route) });
  return { ...result, api };
};

export const renderSignedOut = (ui: ReactElement, route = '/') => renderWith(createTestApi(), ui, route);

export const renderSignedIn = (ui: ReactElement, route = '/') => {
  const api = createTestApi();
  api.store.write('refresh-1');
  return renderWith(api, ui, route);
};