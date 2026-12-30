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
import { ConcurrencyLimiter } from '../api/upload/ConcurrencyLimiter';
import { FolderUploadCoordinator, UnknownQuotaSource } from '../api/upload/FolderUploadCoordinator';
import { UploadQueue } from '../api/upload/UploadQueue';
import { aCurrentUser, aFile, aFolder, aRootFolder, aSession, mockAdminApi, mockAuthApi, mockFileApi, mockFolderApi, mockUploadService, someContents } from './fakes';

export interface TestApi {
  readonly auth: ReturnType<typeof mockAuthApi>;
  readonly admin: ReturnType<typeof mockAdminApi>;
  readonly folders: ReturnType<typeof mockFolderApi>;
  readonly files: ReturnType<typeof mockFileApi>;
  readonly uploadService: ReturnType<typeof mockUploadService>;
  readonly folderUploadService: ReturnType<typeof mockUploadService>;
  readonly saver: Mocked<FileSaver>;
  readonly store: InMemoryRefreshTokenStore;
  readonly tokens: TokenStore;
  readonly services: ApiServices;
}

export const createTestApi = (): TestApi => {
  const auth = mockAuthApi();
  const admin = mockAdminApi();
  const folders = mockFolderApi();
  const files = mockFileApi();
  const uploadService = mockUploadService();
  const folderUploadService = mockUploadService();
  const store = new InMemoryRefreshTokenStore();
  const tokens = new TokenStore(store);
  const saver: Mocked<FileSaver> = { save: vi.fn() };
  const uploads = new UploadQueue(uploadService, () => crypto.randomUUID());
  const folderQueue = new UploadQueue(folderUploadService, () => crypto.randomUUID(), new ConcurrencyLimiter(3));
  const folderUploads = new FolderUploadCoordinator(folders, folderQueue, new UnknownQuotaSource());
  const session = new SessionManager(auth, auth, tokens, new TokenRefresher(auth, tokens));
  auth.refreshToken.mockResolvedValue(aSession());
  auth.getCurrentUser.mockResolvedValue(aCurrentUser());
  folders.getRoot.mockResolvedValue(aRootFolder());
  folders.ensurePath.mockImplementation(async (_parentId, segments) => aFolder({ id: segments.join('/') }));
  folders.list.mockImplementation(async (id) => someContents({ folder: { root: aRootFolder() }[id] ?? aFolder({ id }) }));
  files.download.mockResolvedValue({ file: aFile(), blob: new Blob(['x']) });
  const services: ApiServices = { session, admin, folders, files, uploads, folderUploads, saver };
  return { auth, admin, folders, files, uploadService, folderUploadService, saver, store, tokens, services };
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