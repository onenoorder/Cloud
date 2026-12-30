import { vi } from 'vitest';
import type { Mocked } from 'vitest';
import type { AdminApi, AuthApi, FileApi, FolderApi } from '../api/contracts';
import type { AuthSession, CurrentUserModel, FileItemModel, FolderContents, FolderModel, UserSummaryModel } from '../api/models';
import type { UploadProgress, UploadService } from '../api/upload/uploadTypes';
import type { UploadEntry } from '../hooks/useUploadEntry';

export const mockAuthApi = (): Mocked<AuthApi> => ({
  login: vi.fn(),
  register: vi.fn(),
  refreshToken: vi.fn(),
  logout: vi.fn(),
  changePassword: vi.fn(),
  getCurrentUser: vi.fn(),
});

export const mockAdminApi = (): Mocked<AdminApi> => ({
  listUsers: vi.fn(),
  setStorageAccess: vi.fn(),
  setQuota: vi.fn(),
  deleteUser: vi.fn(),
});

export const mockFolderApi = (): Mocked<FolderApi> => ({
  getRoot: vi.fn(),
  list: vi.fn(),
  create: vi.fn(),
  ensurePath: vi.fn(),
  rename: vi.fn(),
  move: vi.fn(),
  remove: vi.fn(),
});

export const mockFileApi = (): Mocked<FileApi> => ({
  startUpload: vi.fn(),
  uploadChunk: vi.fn(),
  completeUpload: vi.fn(),
  rename: vi.fn(),
  move: vi.fn(),
  remove: vi.fn(),
  download: vi.fn(),
});

export const mockUploadService = (): Mocked<UploadService> => ({
  upload: vi.fn(),
  subscribe: vi.fn((_listener: (progress: UploadProgress) => void) => () => undefined),
});

export const aFolder = (overrides: Partial<FolderModel> = {}): FolderModel => ({
  id: 'folder-1',
  parentId: 'root',
  name: 'Documents',
  isRoot: false,
  ...overrides,
});

export const aRootFolder = (): FolderModel => aFolder({ id: 'root', parentId: null, name: 'root', isRoot: true });

export const aFile = (overrides: Partial<FileItemModel> = {}): FileItemModel => ({
  id: 'file-1',
  folderId: 'root',
  name: 'report.pdf',
  size: 2048,
  contentType: 'application/pdf',
  sha3256: 'abc',
  modifiedAt: new Date('2025-01-02T03:04:05Z'),
  ...overrides,
});

export const someContents = (overrides: Partial<FolderContents> = {}): FolderContents => ({
  folder: aRootFolder(),
  folders: [aFolder()],
  files: [aFile()],
  ...overrides,
});

export const aSession = (overrides: Partial<AuthSession> = {}): AuthSession => ({
  accessToken: 'access-1',
  refreshToken: 'refresh-1',
  expiresAt: new Date('2100-01-01T00:00:00Z'),
  userName: 'alice',
  ...overrides,
});

export const aCurrentUser = (overrides: Partial<CurrentUserModel> = {}): CurrentUserModel => ({
  userName: 'alice',
  role: 'user',
  storageApproved: true,
  mustChangePassword: false,
  ...overrides,
});

export const aUserSummary = (overrides: Partial<UserSummaryModel> = {}): UserSummaryModel => ({
  id: 'user-1',
  userName: 'bob',
  storageApproved: false,
  usedBytes: 1024,
  quotaBytes: 1024 * 1024,
  createdAt: new Date('2025-03-04T05:06:07Z'),
  ...overrides,
});

export const anUploadEntry = (overrides: Partial<UploadEntry> = {}): Mocked<UploadEntry> => ({
  enabled: true,
  folderSupported: false,
  addFiles: vi.fn(),
  addFolderFiles: vi.fn(),
  addDrop: vi.fn(),
  ...overrides,
}) as Mocked<UploadEntry>;
