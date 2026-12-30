import { create } from '@bufbuild/protobuf';
import { timestampFromDate } from '@bufbuild/protobuf/wkt';
import { Code, ConnectError } from '@connectrpc/connect';
import type { Client } from '@connectrpc/connect';
import { ConnectErrorTranslator, ERROR_CODE_TRAILER } from '../errors/ConnectErrorTranslator';
import { AdminPasswordChangeRequiredError, PermissionDeniedError, StorageNotApprovedError } from '../errors/EpicCloudError';
import { UserListSchema, UserSummarySchema } from '../gen/admin_pb';
import type { AdminService } from '../gen/admin_pb';
import { CurrentUserSchema, UserRole } from '../gen/auth_pb';
import type { AuthService } from '../gen/auth_pb';
import { FolderSchema } from '../gen/folders_pb';
import type { FolderService } from '../gen/folders_pb';
import { aCurrentUser } from '../test-utils/fakes';
import { AccessPolicy } from './AccessPolicy';
import { AdminApiClient } from './AdminApiClient';
import { ApiCallGuard } from './ApiCallGuard';
import { AuthApiClient } from './AuthApiClient';
import { FolderApiClient } from './FolderApiClient';
import { LocalHostDetector } from './LocalHostDetector';
import { AuthSessionMapper, CurrentUserMapper, FileItemMapper, FolderContentsMapper, FolderMapper, UserSummaryMapper } from './mappers';

const guard = new ApiCallGuard(new ConnectErrorTranslator());

describe('CurrentUserMapper', () => {
  it.each([
    [UserRole.ADMIN, 'admin'],
    [UserRole.USER, 'user'],
    [UserRole.UNSPECIFIED, 'user'],
  ])('maps role %s to %s when mapping the current user', (role, expected) => {
    // Arrange
    const sut = new CurrentUserMapper();
    const user = create(CurrentUserSchema, { userName: 'root', role, storageApproved: true, mustChangePassword: true });

    // Act
    const model = sut.toModel(user);

    // Assert
    expect(model).toEqual({ userName: 'root', role: expected, storageApproved: true, mustChangePassword: true });
  });
});

describe('UserSummaryMapper', () => {
  it('converts sizes and the creation date when mapping a user summary', () => {
    // Arrange
    const sut = new UserSummaryMapper();
    const created = new Date('2025-01-02T03:04:05Z');
    const user = create(UserSummarySchema, { id: 'u1', userName: 'bob', usedBytes: 5n, quotaBytes: 10n, createdAt: timestampFromDate(created) });

    // Act
    const model = sut.toModel(user);

    // Assert
    expect(model).toEqual({ id: 'u1', userName: 'bob', storageApproved: false, usedBytes: 5, quotaBytes: 10, createdAt: created });
  });
});

describe('AdminApiClient', () => {
  const build = (methods: object) => new AdminApiClient(methods as unknown as Client<typeof AdminService>, guard, new UserSummaryMapper());

  it('maps the users when listing users', async () => {
    // Arrange
    const list = create(UserListSchema, { users: [create(UserSummarySchema, { id: 'u1', userName: 'bob' })] });
    const sut = build({ listUsers: vi.fn().mockResolvedValue(list) });

    // Act
    const users = await sut.listUsers();

    // Assert
    expect(users.map((user) => user.userName)).toEqual(['bob']);
  });

  it('sends the decision and returns the summary when setting storage access', async () => {
    // Arrange
    const setStorageAccess = vi.fn().mockResolvedValue(create(UserSummarySchema, { id: 'u1', storageApproved: true }));
    const sut = build({ setStorageAccess });

    // Act
    const user = await sut.setStorageAccess('u1', true);

    // Assert
    expect([user.storageApproved, setStorageAccess.mock.calls[0]?.[0]]).toEqual([true, { userId: 'u1', approved: true }]);
  });

  it('sends the limit in bytes and returns the summary when setting the quota', async () => {
    // Arrange
    const setQuota = vi.fn().mockResolvedValue(create(UserSummarySchema, { id: 'u1', quotaBytes: 2048n }));
    const sut = build({ setQuota });

    // Act
    const user = await sut.setQuota('u1', 2048);

    // Assert
    expect([user.quotaBytes, setQuota.mock.calls[0]?.[0]]).toEqual([2048, { userId: 'u1', quotaBytes: 2048n }]);
  });

  it('calls the server when deleting a user', async () => {
    // Arrange
    const deleteUser = vi.fn().mockResolvedValue({});
    const sut = build({ deleteUser });

    // Act
    await sut.deleteUser('u1');

    // Assert
    expect(deleteUser).toHaveBeenCalledWith({ userId: 'u1' });
  });

  it('translates the failure when the server rejects the call', async () => {
    // Arrange
    const sut = build({ listUsers: vi.fn().mockRejectedValue(new ConnectError('no', Code.PermissionDenied)) });

    // Act
    const result = sut.listUsers();

    // Assert
    await expect(result).rejects.toBeInstanceOf(PermissionDeniedError);
  });
});

describe('AuthApiClient.getCurrentUser', () => {
  it('maps the current user when the server answers', async () => {
    // Arrange
    const getCurrentUser = vi.fn().mockResolvedValue(create(CurrentUserSchema, { userName: 'ann', role: UserRole.USER }));
    const sut = new AuthApiClient({ getCurrentUser } as unknown as Client<typeof AuthService>, guard, new AuthSessionMapper());

    // Act
    const user = await sut.getCurrentUser();

    // Assert
    expect(user.userName).toBe('ann');
  });
});

describe('FolderApiClient.ensurePath', () => {
  it('sends the segments and returns the deepest folder when ensuring a path', async () => {
    // Arrange
    const ensureFolderPath = vi.fn().mockResolvedValue(create(FolderSchema, { id: 'deep', parentId: 'mid', name: 'Beach' }));
    const folders = new FolderMapper();
    const sut = new FolderApiClient({ ensureFolderPath } as unknown as Client<typeof FolderService>, guard, folders, new FolderContentsMapper(folders, new FileItemMapper()));

    // Act
    const folder = await sut.ensurePath('root', ['Holiday', 'Beach']);

    // Assert
    expect([folder.id, ensureFolderPath.mock.calls[0]?.[0]]).toEqual(['deep', { parentId: 'root', segments: ['Holiday', 'Beach'] }]);
  });
});

describe('ConnectErrorTranslator permission reasons', () => {
  const denied = (reason: string) => new ConnectError('denied', Code.PermissionDenied, new Headers({ [ERROR_CODE_TRAILER]: reason }));

  it.each([
    ['STORAGE_NOT_APPROVED', StorageNotApprovedError],
    ['ADMIN_PASSWORD_CHANGE_REQUIRED', AdminPasswordChangeRequiredError],
    ['SOMETHING_ELSE', PermissionDeniedError],
  ])('maps the error-code trailer %s to the dedicated wrapper when translating', (reason, expected) => {
    // Arrange
    const sut = new ConnectErrorTranslator();

    // Act
    const result = sut.translate(denied(reason));

    // Assert
    expect(result).toBeInstanceOf(expected);
  });

  it('keeps the original error as cause when a reason is translated', () => {
    // Arrange
    const sut = new ConnectErrorTranslator();
    const original = denied('STORAGE_NOT_APPROVED');

    // Act
    const result = sut.translate(original);

    // Assert
    expect(result.cause).toBe(original);
  });
});

describe('LocalHostDetector', () => {
  it.each([
    ['localhost', true],
    ['LOCALHOST', true],
    ['127.0.0.1', true],
    ['[::1]', true],
    ['cloud.example.com', false],
    ['192.168.1.5', false],
  ])('returns %s -> %s when checking a hostname', (hostname, expected) => {
    // Arrange
    const sut = new LocalHostDetector();

    // Act
    const result = sut.isLocal(hostname);

    // Assert
    expect(result).toBe(expected);
  });
});

describe('AccessPolicy', () => {
  it.each([
    ['user', {}, '/', true, 'allow'],
    ['user', {}, '/admin', true, 'go-home'],
    ['user', { mustChangePassword: true }, '/', true, 'change-password'],
    ['admin', { role: 'admin' }, '/', true, 'go-admin'],
    ['admin', { role: 'admin' }, '/admin', true, 'allow'],
    ['admin', { role: 'admin', mustChangePassword: true }, '/admin', true, 'change-password'],
    ['admin', { role: 'admin' }, '/admin', false, 'remote-admin'],
  ] as const)('decides for a %s with %j on %s (local %s) -> %s', (_name, overrides, pathname, local, expected) => {
    // Arrange
    const sut = new AccessPolicy(local);

    // Act
    const decision = sut.decideFor({ account: aCurrentUser(overrides), error: null }, pathname);

    // Assert
    expect(decision).toBe(expected);
  });

  it.each([
    [null, 'loading'],
    [new Error('x'), 'error'],
  ])('decides without an account when the error is %s -> %s', (error, expected) => {
    // Arrange
    const sut = new AccessPolicy(true);

    // Act
    const decision = sut.decideFor({ account: null, error }, '/');

    // Assert
    expect(decision).toBe(expected);
  });
});
