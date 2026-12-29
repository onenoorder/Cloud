import { NetworkError, UnauthorizedError, ValidationError, CancelledError } from '../../errors/EpicCloudError';
import { BlobChunkReader, createSha3Hasher } from './Hasher';
import type { ChunkReader } from './Hasher';
import { ItemNameValidator } from './ItemNameValidator';
import { PathBuilder } from './PathBuilder';
import { RetryPolicy, timeoutSleeper } from './RetryPolicy';
import { UploadManager } from './UploadManager';
import { UploadQueue } from './UploadQueue';
import type { UploadProgress, UploadRequest } from './uploadTypes';
import { aFile, aFolder, aRootFolder, mockFileApi, mockUploadService } from '../../test-utils/fakes';

const fileOf = (content: string, name = 'a.txt', type = 'text/plain'): File => new File([content], name, { type });

const requestOf = (file: File): UploadRequest => ({ id: 'u1', file, folderId: 'root' });

const hexOf = (content: string): string => {
  const hasher = createSha3Hasher();
  hasher.update(new TextEncoder().encode(content));
  return hasher.digestHex();
};

const instantSleep = vi.fn(async () => undefined);

const buildManager = (chunkSize = 3) => {
  const api = mockFileApi();
  api.startUpload.mockResolvedValue({ sessionId: 's1', chunkSize });
  api.uploadChunk.mockResolvedValue(0);
  api.completeUpload.mockResolvedValue(aFile());
  const reader: ChunkReader = new BlobChunkReader();
  const sut = new UploadManager(api, new RetryPolicy(3, 10, instantSleep), reader, createSha3Hasher);
  const events: UploadProgress[] = [];
  sut.subscribe((e) => events.push(e));
  return { api, sut, events };
};

describe('ItemNameValidator', () => {
  const sut = new ItemNameValidator();

  it.each(['report.pdf', 'My Folder', 'a.b.c', 'CONSOLE', 'x'.repeat(255)])('accepts %s when validating', (name) => {
    // Arrange

    // Act
    const valid = sut.isValid(name);

    // Assert
    expect(valid).toBe(true);
  });

  it.each(['', 'x'.repeat(256), '.', '..', 'a/b', 'a\\b', 'a:b', 'a*b', 'a?b', 'a"b', 'a<b', 'a>b', 'a|b', 'a\u0001b', 'a\u007f', 'name.', 'name ', 'CON', 'nul', 'COM1', 'lpt9.txt', 'aux.log'])(
    'rejects %j when validating',
    (name) => {
      // Arrange

      // Act
      const violation = sut.firstViolation(name);

      // Assert
      expect(violation).not.toBeNull();
    },
  );

  it('throws ValidationError when an invalid name is asserted', () => {
    // Arrange

    // Act
    const act = () => sut.assertValid('a/b');

    // Assert
    expect(act).toThrow(ValidationError);
  });

  it('does not throw when a valid name is asserted', () => {
    // Arrange

    // Act
    const act = () => sut.assertValid('ok.txt');

    // Assert
    expect(act).not.toThrow();
  });
});

describe('PathBuilder', () => {
  it('joins folder names without the root when building a path', () => {
    // Arrange
    const sut = new PathBuilder();

    // Act
    const path = sut.fromFolders([aRootFolder(), aFolder({ name: 'Docs' }), aFolder({ name: 'Taxes' })]);

    // Assert
    expect(path).toBe('/Docs/Taxes');
  });

  it.each([
    ['/Docs', 'a.txt', '/Docs/a.txt'],
    ['/Docs/', 'a.txt', '/Docs/a.txt'],
  ])('joins %s and %s into %s', (parent, name, expected) => {
    // Arrange
    const sut = new PathBuilder();

    // Act
    const path = sut.join(parent, name);

    // Assert
    expect(path).toBe(expected);
  });
});

describe('RetryPolicy', () => {
  it('retries with exponential backoff when a NetworkError occurs', async () => {
    // Arrange
    const sleep = vi.fn(async (_milliseconds: number) => undefined);
    const sut = new RetryPolicy(3, 100, sleep);
    const operation = vi.fn().mockRejectedValueOnce(new NetworkError('x')).mockRejectedValueOnce(new NetworkError('x')).mockResolvedValue('ok');

    // Act
    const result = await sut.execute(operation);

    // Assert
    expect([result, sleep.mock.calls.map((c) => c[0])]).toEqual(['ok', [100, 200]]);
  });

  it('gives up with the last error when the attempts are exhausted', async () => {
    // Arrange
    const sut = new RetryPolicy(2, 1, async () => undefined);
    const operation = vi.fn().mockRejectedValue(new NetworkError('down'));

    // Act
    const result = sut.execute(operation);

    // Assert
    await expect(result).rejects.toBeInstanceOf(NetworkError);
  });

  it('does not retry when the error is not a NetworkError', async () => {
    // Arrange
    const sut = new RetryPolicy(3, 1, async () => undefined);
    const operation = vi.fn().mockRejectedValue(new UnauthorizedError('no'));

    // Act
    await sut.execute(operation).catch(() => undefined);

    // Assert
    expect(operation).toHaveBeenCalledTimes(1);
  });

  it('resolves after the delay when the timeout sleeper is used', async () => {
    // Arrange
    vi.useFakeTimers();
    const done = vi.fn();

    // Act
    void timeoutSleeper(50).then(done);
    await vi.advanceTimersByTimeAsync(50);

    // Assert
    expect(done).toHaveBeenCalledTimes(1);
    vi.useRealTimers();
  });
});

describe('Sha3Hasher', () => {
  it.each([
    ['', 'a7ffc6f8bf1ed76651c14756a061d662f580ff4de43b49fa82d80a4b80f8434a'],
    ['abc', '3a985da74fe225b2045c172d6bd390bd855f086e3e9d525b46bfe24511431532'],
  ])('produces the SHA3-256 digest of %j when hashing', (input, expected) => {
    // Arrange

    // Act
    const digest = hexOf(input);

    // Assert
    expect(digest).toBe(expected);
  });

  it('matches the one-shot digest when data is hashed incrementally', () => {
    // Arrange
    const hasher = createSha3Hasher();

    // Act
    hasher.update(new TextEncoder().encode('a'));
    hasher.update(new TextEncoder().encode('bc'));

    // Assert
    expect(hasher.digestHex()).toBe(hexOf('abc'));
  });
});

describe('UploadManager', () => {
  it('uploads sequential chunks with the server chunk size when uploading', async () => {
    // Arrange
    const { api, sut } = buildManager(3);

    // Act
    await sut.upload(requestOf(fileOf('abcdefgh')));

    // Assert
    expect(api.uploadChunk.mock.calls.map((c) => [c[1], c[2].length])).toEqual([[0, 3], [3, 3], [6, 2]]);
  });

  it('completes with the SHA3-256 of the whole file when uploading', async () => {
    // Arrange
    const { api, sut } = buildManager(3);

    // Act
    await sut.upload(requestOf(fileOf('abcdefgh')));

    // Assert
    expect(api.completeUpload).toHaveBeenCalledWith('s1', hexOf('abcdefgh'), undefined);
  });

  it('starts the upload with name, size and content type when uploading', async () => {
    // Arrange
    const { api, sut } = buildManager();

    // Act
    await sut.upload(requestOf(fileOf('abc', 'n.txt', '')));

    // Assert
    expect(api.startUpload.mock.calls[0]?.[0]).toEqual({ folderId: 'root', name: 'n.txt', size: 3, contentType: 'application/octet-stream' });
  });

  it('completes an empty file without sending chunks when the size is zero', async () => {
    // Arrange
    const { api, sut } = buildManager();

    // Act
    await sut.upload(requestOf(fileOf('')));

    // Assert
    expect([api.uploadChunk.mock.calls.length, api.completeUpload.mock.calls[0]?.[1]]).toEqual([0, hexOf('')]);
  });

  it('reports progress and completion when uploading', async () => {
    // Arrange
    const { sut, events } = buildManager(3);

    // Act
    await sut.upload(requestOf(fileOf('abcdef')));

    // Assert
    expect(events.map((e) => [e.status, e.loadedBytes])).toEqual([['uploading', 3], ['uploading', 6], ['done', 6]]);
  });

  it('stops notifying a progress listener when it unsubscribed', async () => {
    // Arrange
    const { sut } = buildManager();
    const listener = vi.fn();
    sut.subscribe(listener)();

    // Act
    await sut.upload(requestOf(fileOf('abc')));

    // Assert
    expect(listener).not.toHaveBeenCalled();
  });

  it('retries a chunk without hashing it twice when a NetworkError occurs', async () => {
    // Arrange
    const { api, sut } = buildManager(8);
    api.uploadChunk.mockRejectedValueOnce(new NetworkError('x')).mockResolvedValue(0);

    // Act
    await sut.upload(requestOf(fileOf('abcdefgh')));

    // Assert
    expect([api.uploadChunk.mock.calls.length, api.completeUpload.mock.calls[0]?.[1]]).toEqual([2, hexOf('abcdefgh')]);
  });

  it('reports failure with the wrapper message when a chunk fails permanently', async () => {
    // Arrange
    const { api, sut, events } = buildManager();
    api.uploadChunk.mockRejectedValue(new UnauthorizedError('Please sign in again.'));

    // Act
    await sut.upload(requestOf(fileOf('abc'))).catch(() => undefined);

    // Assert
    expect(events.at(-1)).toMatchObject({ status: 'failed', message: 'Please sign in again.' });
  });

  it('throws CancelledError and reports cancelled when the signal is aborted', async () => {
    // Arrange
    const { sut, events } = buildManager();
    const controller = new AbortController();
    controller.abort();

    // Act
    const result = sut.upload(requestOf(fileOf('abc')), controller.signal);

    // Assert
    await expect(result).rejects.toBeInstanceOf(CancelledError);
    expect(events.at(-1)?.status).toBe('cancelled');
  });

  it('uses a chunk size of at least one byte when the server returns zero', async () => {
    // Arrange
    const { api, sut } = buildManager(0);

    // Act
    await sut.upload(requestOf(fileOf('ab')));

    // Assert
    expect(api.uploadChunk).toHaveBeenCalledTimes(2);
  });
});

describe('UploadQueue', () => {
  const build = () => {
    const service = mockUploadService();
    service.upload.mockResolvedValue(aFile());
    let counter = 0;
    const sut = new UploadQueue(service, () => `id-${counter++}`);
    return { service, sut, push: (p: UploadProgress) => service.subscribe.mock.calls[0]?.[0](p) };
  };

  const progress = (id: string, status: UploadProgress['status']): UploadProgress => ({
    id,
    fileName: 'a.txt',
    folderId: 'root',
    loadedBytes: 1,
    totalBytes: 2,
    status,
    message: null,
  });

  it('adds queued items and uploads them one after another when files are enqueued', async () => {
    // Arrange
    const { service, sut } = build();

    // Act
    sut.enqueue([fileOf('a'), fileOf('b', 'b.txt')], 'root');
    await vi.waitFor(() => expect(service.upload).toHaveBeenCalledTimes(2));

    // Assert
    expect(sut.snapshot().map((i) => i.fileName)).toEqual(['a.txt', 'b.txt']);
  });

  it('notifies subscribers when the queue changes', () => {
    // Arrange
    const { sut } = build();
    const listener = vi.fn();
    sut.subscribe(listener);

    // Act
    sut.enqueue([fileOf('a')], 'root');

    // Assert
    expect(listener).toHaveBeenCalled();
  });

  it('applies progress events to the matching item when the service reports progress', () => {
    // Arrange
    const { sut, push } = build();
    sut.enqueue([fileOf('a')], 'root');

    // Act
    push(progress('id-0', 'uploading'));

    // Assert
    expect(sut.snapshot()[0]?.status).toBe('uploading');
  });

  it('notifies completion listeners when an upload is done', () => {
    // Arrange
    const { sut, push } = build();
    const listener = vi.fn();
    sut.onCompleted(listener);
    sut.enqueue([fileOf('a')], 'root');

    // Act
    push(progress('id-0', 'done'));

    // Assert
    expect(listener).toHaveBeenCalledTimes(1);
  });

  it('aborts the upload and marks the item cancelled when cancelled', async () => {
    // Arrange
    const { service, sut, push } = build();
    sut.enqueue([fileOf('a')], 'root');

    // Act
    sut.cancel('id-0');
    await vi.waitFor(() => expect(service.upload).toHaveBeenCalled());
    push(progress('id-0', 'uploading'));

    // Assert
    expect([sut.snapshot()[0]?.status, service.upload.mock.calls[0]?.[1]?.aborted]).toEqual(['cancelled', true]);
  });

  it('removes finished items when finished items are cleared', () => {
    // Arrange
    const { sut, push } = build();
    sut.enqueue([fileOf('a'), fileOf('b')], 'root');
    push(progress('id-0', 'done'));

    // Act
    sut.clearFinished();

    // Assert
    expect(sut.snapshot().map((i) => i.id)).toEqual(['id-1']);
  });

  it('keeps processing the queue when an upload fails', async () => {
    // Arrange
    const { service, sut } = build();
    service.upload.mockRejectedValueOnce(new NetworkError('x')).mockResolvedValue(aFile());

    // Act
    sut.enqueue([fileOf('a'), fileOf('b')], 'root');

    // Assert
    await vi.waitFor(() => expect(service.upload).toHaveBeenCalledTimes(2));
  });
});
