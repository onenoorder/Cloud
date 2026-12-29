import { create } from '@bufbuild/protobuf';
import { Code, ConnectError } from '@connectrpc/connect';
import type { Client } from '@connectrpc/connect';
import { ConnectErrorTranslator } from '../errors/ConnectErrorTranslator';
import { NotFoundError, UnauthorizedError } from '../errors/EpicCloudError';
import { AuthResponseSchema } from '../gen/auth_pb';
import type { AuthService } from '../gen/auth_pb';
import { FileChunkSchema, FileItemSchema, UploadChunkResponseSchema, UploadSessionSchema } from '../gen/files_pb';
import type { FileService } from '../gen/files_pb';
import { FolderContentSchema, FolderSchema } from '../gen/folders_pb';
import type { FolderService } from '../gen/folders_pb';
import { ApiCallGuard } from './ApiCallGuard';
import { AuthApiClient } from './AuthApiClient';
import { FileApiClient } from './FileApiClient';
import { FolderApiClient } from './FolderApiClient';
import { AuthSessionMapper, FileItemMapper, FolderContentsMapper, FolderMapper } from './mappers';

const guard = new ApiCallGuard(new ConnectErrorTranslator());

describe('AuthApiClient', () => {
  const build = (methods: object) => new AuthApiClient(methods as unknown as Client<typeof AuthService>, guard, new AuthSessionMapper());

  it('returns a session model when login succeeds', async () => {
    // Arrange
    const login = vi.fn().mockResolvedValue(create(AuthResponseSchema, { accessToken: 'a', refreshToken: 'r', userName: 'bob' }));
    const sut = build({ login });

    // Act
    const session = await sut.login('bob', 'pw');

    // Assert
    expect([session.accessToken, login.mock.calls[0]?.[0]]).toEqual(['a', { userName: 'bob', password: 'pw' }]);
  });

  it('translates the failure into UnauthorizedError when login is rejected', async () => {
    // Arrange
    const sut = build({ login: vi.fn().mockRejectedValue(new ConnectError('bad', Code.Unauthenticated)) });

    // Act
    const result = sut.login('bob', 'pw');

    // Assert
    await expect(result).rejects.toBeInstanceOf(UnauthorizedError);
  });

  it.each([
    ['register', (s: AuthApiClient) => s.register('u', 'p')],
    ['refreshToken', (s: AuthApiClient) => s.refreshToken('r')],
  ])('maps the response when %s succeeds', async (method, call) => {
    // Arrange
    const sut = build({ [method]: vi.fn().mockResolvedValue(create(AuthResponseSchema, { userName: 'zed' })) });

    // Act
    const session = await call(sut);

    // Assert
    expect(session.userName).toBe('zed');
  });

  it.each([
    ['logout', (s: AuthApiClient) => s.logout('r')],
    ['changePassword', (s: AuthApiClient) => s.changePassword('a', 'b')],
  ])('calls the server when %s is invoked', async (method, call) => {
    // Arrange
    const rpc = vi.fn().mockResolvedValue({});
    const sut = build({ [method]: rpc });

    // Act
    await call(sut);

    // Assert
    expect(rpc).toHaveBeenCalledTimes(1);
  });
});

describe('FolderApiClient', () => {
  const folderMapper = new FolderMapper();
  const build = (methods: object) =>
    new FolderApiClient(methods as unknown as Client<typeof FolderService>, guard, folderMapper, new FolderContentsMapper(folderMapper, new FileItemMapper()));

  it.each([
    ['getRoot', (s: FolderApiClient) => s.getRoot()],
    ['createFolder', (s: FolderApiClient) => s.create('p', 'n')],
    ['renameFolder', (s: FolderApiClient) => s.rename('f', 'n')],
    ['moveFolder', (s: FolderApiClient) => s.move('f', 'p')],
  ])('maps the folder when %s succeeds', async (method, call) => {
    // Arrange
    const sut = build({ [method]: vi.fn().mockResolvedValue(create(FolderSchema, { id: 'x', name: 'N' })) });

    // Act
    const folder = await call(sut);

    // Assert
    expect(folder.id).toBe('x');
  });

  it('maps folders and files when listing a folder', async () => {
    // Arrange
    const content = create(FolderContentSchema, { folder: { id: 'r' }, files: [{ id: 'a' }] });
    const sut = build({ listFolder: vi.fn().mockResolvedValue(content) });

    // Act
    const result = await sut.list('r');

    // Assert
    expect(result.files).toHaveLength(1);
  });

  it('translates the failure into NotFoundError when the folder does not exist', async () => {
    // Arrange
    const sut = build({ deleteFolder: vi.fn().mockRejectedValue(new ConnectError('nf', Code.NotFound)) });

    // Act
    const result = sut.remove('x');

    // Assert
    await expect(result).rejects.toBeInstanceOf(NotFoundError);
  });

  it('resolves when a folder is deleted', async () => {
    // Arrange
    const deleteFolder = vi.fn().mockResolvedValue({});
    const sut = build({ deleteFolder });

    // Act
    await sut.remove('x');

    // Assert
    expect(deleteFolder).toHaveBeenCalledWith({ folderId: 'x' });
  });
});

describe('FileApiClient', () => {
  const build = (methods: object) => new FileApiClient(methods as unknown as Client<typeof FileService>, guard, new FileItemMapper());

  it('sends the size as bigint and returns the session when starting an upload', async () => {
    // Arrange
    const startUpload = vi.fn().mockResolvedValue(create(UploadSessionSchema, { sessionId: 's', chunkSize: 4 }));
    const sut = build({ startUpload });

    // Act
    const session = await sut.startUpload({ folderId: 'f', name: 'n', size: 9, contentType: 't' });

    // Assert
    expect([session, startUpload.mock.calls[0]?.[0].size]).toEqual([{ sessionId: 's', chunkSize: 4 }, 9n]);
  });

  it('returns the received byte count when a chunk is uploaded', async () => {
    // Arrange
    const uploadChunk = vi.fn().mockResolvedValue(create(UploadChunkResponseSchema, { receivedBytes: 5n }));
    const sut = build({ uploadChunk });

    // Act
    const received = await sut.uploadChunk('s', 0, new Uint8Array(5));

    // Assert
    expect(received).toBe(5);
  });

  it.each([
    ['completeUpload', (s: FileApiClient) => s.completeUpload('s', 'h')],
    ['renameFile', (s: FileApiClient) => s.rename('f', 'n')],
    ['moveFile', (s: FileApiClient) => s.move('f', 'p')],
  ])('maps the file when %s succeeds', async (method, call) => {
    // Arrange
    const sut = build({ [method]: vi.fn().mockResolvedValue(create(FileItemSchema, { id: 'file', name: 'x' })) });

    // Act
    const file = await call(sut);

    // Assert
    expect(file.id).toBe('file');
  });

  it('resolves when a file is deleted', async () => {
    // Arrange
    const deleteFile = vi.fn().mockResolvedValue({});
    const sut = build({ deleteFile });

    // Act
    await sut.remove('x');

    // Assert
    expect(deleteFile).toHaveBeenCalledWith({ fileId: 'x' });
  });

  it('collects metadata from the first chunk and data from all chunks when downloading', async () => {
    // Arrange
    async function* stream() {
      yield create(FileChunkSchema, { data: new Uint8Array([1, 2]), file: { id: 'a', name: 'a.bin', contentType: 'text/plain' } });
      yield create(FileChunkSchema, { data: new Uint8Array([3]) });
    }
    const sut = build({ download: vi.fn(() => stream()) });

    // Act
    const result = await sut.download('a');

    // Assert
    expect([result.file?.name, result.blob.size, result.blob.type]).toEqual(['a.bin', 3, 'text/plain']);
  });

  it('translates stream failures when a download fails', async () => {
    // Arrange
    const failing = { [Symbol.asyncIterator]: () => ({ next: () => Promise.reject(new ConnectError('nf', Code.NotFound)) }) };
    const sut = build({ download: vi.fn(() => failing) });

    // Act
    const result = sut.download('a');

    // Assert
    await expect(result).rejects.toBeInstanceOf(NotFoundError);
  });
});
