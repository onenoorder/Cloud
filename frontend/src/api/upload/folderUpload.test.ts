import { NetworkError, StorageNotApprovedError, UnknownApiError, ConflictError } from '../../errors/EpicCloudError';
import { aFile, aFolder, mockFolderApi, mockUploadService, someContents } from '../../test-utils/fakes';
import { ConcurrencyLimiter } from './ConcurrencyLimiter';
import { ExistingNameLookup } from './ExistingNameLookup';
import { FolderPathEnsurer } from './FolderPathEnsurer';
import { FolderPickerSupport } from './FolderPickerSupport';
import { FolderTreeReader } from './FolderTreeReader';
import { FolderUploadCoordinator, UnknownQuotaSource } from './FolderUploadCoordinator';
import type { QuotaSource } from './FolderUploadCoordinator';
import type { FolderTree, PlanReview, UploadPlan } from './folderUploadTypes';
import { TopLevelRenamer } from './TopLevelRenamer';
import { UploadPlanBuilder } from './UploadPlanBuilder';
import { UploadQueue } from './UploadQueue';
import type { UploadProgress, UploadRequest } from './uploadTypes';

const fileAt = (path: string, size = 1): File => {
  const file = new File(['x'.repeat(size)], path.split('/').pop() ?? path);
  Object.defineProperty(file, 'webkitRelativePath', { value: path });
  return file;
};

const treeOf = (dirs: string[][], files: [string[], string, number?][]): FolderTree => ({
  dirs,
  files: files.map(([dir, name, size]) => ({ dir, file: new File(['x'.repeat(size ?? 1)], name) })),
});

const context = (existingFolderNames: string[] = [], remainingBytes: number | null = null) => ({ existingFolderNames, remainingBytes });

const deferred = () => {
  let release: () => void = () => undefined;
  const promise = new Promise<void>((resolve) => {
    release = resolve;
  });
  return { promise, release };
};

describe('ConcurrencyLimiter', () => {
  it('runs at most the limit of tasks at once when more tasks are queued', async () => {
    // Arrange
    const sut = new ConcurrencyLimiter(2);
    const gates = [deferred(), deferred(), deferred(), deferred()];
    const counters = { active: 0, peak: 0 };
    const task = (gate: ReturnType<typeof deferred>) => async () => {
      counters.active += 1;
      counters.peak = Math.max(counters.peak, counters.active);
      await gate.promise;
      counters.active -= 1;
    };

    // Act
    const all = Promise.all(gates.map((gate) => sut.run(task(gate))));
    await Promise.resolve();
    gates.forEach((gate) => gate.release());
    await all;

    // Assert
    expect(counters.peak).toBe(2);
  });

  it('frees the slot when a task fails', async () => {
    // Arrange
    const sut = new ConcurrencyLimiter(1);
    await sut.run(() => Promise.reject(new NetworkError('x'))).catch(() => undefined);

    // Act
    const result = await sut.run(() => Promise.resolve('next'));

    // Assert
    expect(result).toBe('next');
  });
});

describe('UploadQueue (folder upload additions)', () => {
  const build = (limit: number) => {
    const service = mockUploadService();
    const listeners: ((progress: UploadProgress) => void)[] = [];
    service.subscribe.mockImplementation((listener) => {
      listeners.push(listener);
      return () => undefined;
    });
    let counter = 0;
    const queue = new UploadQueue(service, () => `id-${counter++}`, new ConcurrencyLimiter(limit));
    return { service, queue, emit: (progress: UploadProgress) => listeners.forEach((listener) => listener(progress)) };
  };

  it('uploads up to the concurrency limit at once when many files are enqueued', async () => {
    // Arrange
    const { service, queue } = build(3);
    service.upload.mockReturnValue(new Promise(() => undefined));

    // Act
    queue.enqueue(['a', 'b', 'c', 'd', 'e'].map((name) => new File(['x'], name)), 'f1');
    await Promise.resolve();

    // Assert
    expect(service.upload).toHaveBeenCalledTimes(3);
  });

  it('cancels every unfinished item when all are cancelled', () => {
    // Arrange
    const { service, queue } = build(1);
    service.upload.mockReturnValue(new Promise(() => undefined));
    queue.enqueue([new File(['x'], 'a'), new File(['x'], 'b')], 'f1');

    // Act
    queue.cancelAll();

    // Assert
    expect(queue.snapshot().map((item) => item.status)).toEqual(['cancelled', 'cancelled']);
  });

  it('reports the failure to listeners when an upload is rejected', async () => {
    // Arrange
    const { service, queue } = build(1);
    const failure = new NetworkError('down');
    const listener = vi.fn();
    queue.onFailed(listener);
    service.upload.mockRejectedValue(failure);

    // Act
    queue.enqueue([new File(['x'], 'a')], 'f1');
    await vi.waitFor(() => expect(listener).toHaveBeenCalledWith({ id: 'id-0', error: failure }));

    // Assert
    expect(listener).toHaveBeenCalledTimes(1);
  });

  it('uploads failed items again when failed items are retried', async () => {
    // Arrange
    const { service, queue, emit } = build(1);
    const failed = (request: UploadRequest): UploadProgress => ({ id: request.id, folderId: 'f1', fileName: 'a', loadedBytes: 0, totalBytes: 1, status: 'failed', message: 'no' });
    service.upload.mockImplementationOnce(async (request) => {
      emit(failed(request));
      throw new NetworkError('down');
    });
    service.upload.mockResolvedValue(aFile());
    queue.enqueue([new File(['x'], 'a')], 'f1');
    await vi.waitFor(() => expect(queue.snapshot()[0]?.status).toBe('failed'));

    // Act
    queue.retryFailed();
    await vi.waitFor(() => expect(service.upload).toHaveBeenCalledTimes(2));

    // Assert
    expect(queue.snapshot()[0]?.status).toBe('queued');
  });

  it('ignores retry for items that are not failed', async () => {
    // Arrange
    const { service, queue } = build(1);
    service.upload.mockReturnValue(new Promise(() => undefined));
    queue.enqueue([new File(['x'], 'a')], 'f1');
    await Promise.resolve();

    // Act
    queue.retryFailed();

    // Assert
    expect(service.upload).toHaveBeenCalledTimes(1);
  });
});

describe('FolderTreeReader', () => {
  const sut = new FolderTreeReader();

  it('creates every parent folder once when reading a picked folder', () => {
    // Arrange
    const files = [fileAt('Top/a.txt'), fileAt('Top/sub/b.txt'), fileAt('Top/sub/c.txt')];

    // Act
    const tree = sut.fromFileList(files);

    // Assert
    expect(tree.dirs).toEqual([['Top'], ['Top', 'sub']]);
    expect(tree.files.map((entry) => entry.dir)).toEqual([['Top'], ['Top', 'sub'], ['Top', 'sub']]);
  });

  it('places loose files in the target folder when they have no relative path', () => {
    // Arrange
    const files = [new File(['x'], 'loose.txt')];

    // Act
    const tree = sut.fromFileList(files);

    // Assert
    expect(tree).toEqual({ dirs: [], files: [{ dir: [], file: files[0] }] });
  });

  const fileEntry = (name: string) =>
    ({ isFile: true, isDirectory: false, name, file: (ok: (file: File) => void) => ok(new File(['x'], name)) }) as unknown as FileSystemEntry;

  const dirEntry = (name: string, children: FileSystemEntry[]) => {
    let offset = 0;
    const readEntries = (ok: (batch: FileSystemEntry[]) => void) => {
      ok(children.slice(offset, offset + 2));
      offset += 2;
    };
    return { isFile: false, isDirectory: true, name, createReader: () => ({ readEntries }) } as unknown as FileSystemEntry;
  };

  it('reads nested and empty folders in batches when entries are dropped', async () => {
    // Arrange
    const inner = dirEntry('inner', [fileEntry('c.txt')]);
    const top = dirEntry('Top', [fileEntry('a.txt'), fileEntry('b.txt'), inner, dirEntry('empty', [])]);

    // Act
    const tree = await sut.fromEntries([top, fileEntry('loose.txt')]);

    // Assert
    expect(tree.dirs).toEqual([['Top'], ['Top', 'inner'], ['Top', 'empty']]);
    expect(tree.files.map((entry) => [...entry.dir, entry.file.name].join('/'))).toEqual(['Top/a.txt', 'Top/b.txt', 'Top/inner/c.txt', 'loose.txt']);
  });

  it('reads the dropped entries when the transfer exposes them', async () => {
    // Arrange
    const items = [{ webkitGetAsEntry: () => dirEntry('Top', [fileEntry('a.txt')]) }];

    // Act
    const tree = await sut.fromDataTransfer({ items, files: [] } as unknown as DataTransfer);

    // Assert
    expect(tree.dirs).toEqual([['Top']]);
  });

  it('falls back to the plain files when the transfer has no entries', async () => {
    // Arrange
    const file = new File(['x'], 'plain.txt');
    const items = [{ webkitGetAsEntry: () => null }];

    // Act
    const tree = await sut.fromDataTransfer({ items, files: [file] } as unknown as DataTransfer);

    // Assert
    expect(tree.files.map((entry) => entry.file)).toEqual([file]);
  });

  it('throws UnknownApiError when a dropped file cannot be read', async () => {
    // Arrange
    const broken = { isFile: true, isDirectory: false, name: 'x', file: (_ok: unknown, fail: (cause: unknown) => void) => fail('denied') } as unknown as FileSystemEntry;

    // Act
    const result = sut.fromEntries([broken]);

    // Assert
    await expect(result).rejects.toBeInstanceOf(UnknownApiError);
  });
});

describe('UploadPlanBuilder', () => {
  const sut = new UploadPlanBuilder();

  it('skips hidden system files and counts them when building a plan', () => {
    // Arrange
    const tree = treeOf([['Top']], [[['Top'], '.DS_Store'], [['Top'], 'Thumbs.db'], [['Top'], 'DESKTOP.INI'], [['Top'], 'a.txt']]);

    // Act
    const plan = sut.build(tree, context());

    // Assert
    expect(plan.files.map((entry) => entry.file.name)).toEqual(['a.txt']);
    expect(plan.hiddenSkipped).toBe(3);
  });

  it('reports invalid files and folders and drops everything below an invalid folder', () => {
    // Arrange
    const tree = treeOf([['Top'], ['Top', 'a:b'], ['Top', 'a:b', 'deep']], [[['Top', 'a:b', 'deep'], 'x.txt'], [['Top'], 'bad?.txt'], [['Top'], 'ok.txt']]);

    // Act
    const plan = sut.build(tree, context());

    // Assert
    expect(plan.invalid.map((issue) => issue.path)).toEqual(['Top/a:b', 'Top/bad?.txt']);
    expect(plan.files.map((entry) => entry.file.name)).toEqual(['ok.txt']);
    expect(plan.dirs).toEqual([['Top']]);
  });

  it('reports a folder that is nested too deeply when it exceeds the segment limit', () => {
    // Arrange
    const deep = Array.from({ length: 33 }, (_, index) => `d${index}`);

    // Act
    const plan = sut.build(treeOf([deep], []), context());

    // Assert
    expect(plan.invalid[0]?.reason).toMatch(/nested too deeply/);
  });

  it.each([
    [100, 10, false],
    [5, 10, true],
    [null, 10, false],
  ])('flags the quota when remaining is %s and total is %s -> %s', (remaining, size, exceeded) => {
    // Arrange
    const tree = treeOf([], [[[], 'big.bin', size]]);

    // Act
    const plan = sut.build(tree, context([], remaining));

    // Assert
    expect(plan.quotaExceeded).toBe(exceeded);
    expect(plan.totalBytes).toBe(size);
  });

  it('lists top level folders that already exist ignoring case when building a plan', () => {
    // Arrange
    const tree = treeOf([['Photos'], ['Photos', 'Sub'], ['Other']], []);

    // Act
    const plan = sut.build(tree, context(['photos']));

    // Assert
    expect(plan.conflicts).toEqual(['Photos']);
  });
});

describe('TopLevelRenamer', () => {
  const basePlan = (dirs: string[][], files: [string[], string][], conflicts: string[]): UploadPlan => ({
    ...new UploadPlanBuilder().build(treeOf(dirs, files), context()),
    conflicts,
  });

  it('renames conflicting top level folders to the first free numbered name when applied', () => {
    // Arrange
    const plan = basePlan([['Photos'], ['Photos', 'Sub']], [[['Photos', 'Sub'], 'a.txt']], ['Photos']);

    // Act
    const renamed = new TopLevelRenamer().apply(plan, ['Photos', 'photos (1)']);

    // Assert
    expect(renamed.dirs).toEqual([['Photos (2)'], ['Photos (2)', 'Sub']]);
    expect(renamed.files[0]?.dir).toEqual(['Photos (2)', 'Sub']);
    expect(renamed.conflicts).toEqual([]);
  });

  it('keeps loose files and other folders when applied', () => {
    // Arrange
    const plan = basePlan([['Photos'], ['Docs']], [[[], 'loose.txt']], ['Photos']);

    // Act
    const renamed = new TopLevelRenamer().apply(plan, ['Photos']);

    // Assert
    expect(renamed.dirs).toEqual([['Photos (1)'], ['Docs']]);
    expect(renamed.files[0]?.dir).toEqual([]);
  });
});

describe('FolderPathEnsurer', () => {
  it('returns the root without a call when the path is empty', async () => {
    // Arrange
    const folders = mockFolderApi();
    const sut = new FolderPathEnsurer(folders);

    // Act
    const id = await sut.ensure('root', []);

    // Assert
    expect(id).toBe('root');
    expect(folders.ensurePath).not.toHaveBeenCalled();
  });

  it('calls the server once per path when the same path is ensured repeatedly', async () => {
    // Arrange
    const folders = mockFolderApi();
    folders.ensurePath.mockResolvedValue(aFolder({ id: 'deep' }));
    const sut = new FolderPathEnsurer(folders);

    // Act
    const ids = await Promise.all([sut.ensure('root', ['A', 'B']), sut.ensure('root', ['A', 'B'])]);

    // Assert
    expect(ids).toEqual(['deep', 'deep']);
    expect(folders.ensurePath).toHaveBeenCalledTimes(1);
  });

  it('asks the server again when a previous attempt failed', async () => {
    // Arrange
    const folders = mockFolderApi();
    folders.ensurePath.mockRejectedValueOnce(new NetworkError('down')).mockResolvedValue(aFolder({ id: 'ok' }));
    const sut = new FolderPathEnsurer(folders);
    await sut.ensure('root', ['A']).catch(() => undefined);

    // Act
    const id = await sut.ensure('root', ['A']);

    // Assert
    expect(id).toBe('ok');
  });
});

describe('ExistingNameLookup', () => {
  it('finds file names ignoring case and lists each folder once', async () => {
    // Arrange
    const folders = mockFolderApi();
    folders.list.mockResolvedValue(someContents({ files: [aFile({ name: 'Report.PDF' })] }));
    const sut = new ExistingNameLookup(folders);

    // Act
    const results = [await sut.hasFile('f1', 'report.pdf'), await sut.hasFile('f1', 'other.pdf')];

    // Assert
    expect(results).toEqual([true, false]);
    expect(folders.list).toHaveBeenCalledTimes(1);
  });
});

describe('FolderPickerSupport', () => {
  it.each([
    ['supported', { webkitdirectory: false }, true],
    ['unsupported', {}, false],
  ])('detects %s folder picking when the input exposes webkitdirectory accordingly', (_label, input, supported) => {
    // Arrange
    const document = { createElement: () => input } as unknown as Document;

    // Act
    const result = new FolderPickerSupport().isSupported(document);

    // Assert
    expect(result).toBe(supported);
  });
});

describe('FolderUploadCoordinator', () => {
  const build = (quota: QuotaSource = new UnknownQuotaSource()) => {
    const folders = mockFolderApi();
    const service = mockUploadService();
    let emit: (progress: UploadProgress) => void = () => undefined;
    service.subscribe.mockImplementation((listener) => {
      emit = listener;
      return () => undefined;
    });
    let counter = 0;
    const queue = new UploadQueue(service, () => `id-${counter++}`, new ConcurrencyLimiter(3));
    folders.list.mockResolvedValue(someContents({ folders: [], files: [] }));
    folders.ensurePath.mockImplementation(async (_parent, segments) => aFolder({ id: segments.join('/') }));
    service.upload.mockImplementation(async (request) => {
      emit({ id: request.id, folderId: request.folderId, fileName: request.file.name, loadedBytes: request.file.size, totalBytes: request.file.size, status: 'done', message: null });
      return aFile();
    });
    return { folders, service, queue, emit: (progress: UploadProgress) => emit(progress), sut: new FolderUploadCoordinator(folders, queue, quota) };
  };

  const review = (plan: UploadPlan): PlanReview => ({ plan, targetFolderId: 'root', takenNames: ['Photos'] });

  const planOf = (tree: FolderTree, existing: string[] = []): UploadPlan => new UploadPlanBuilder().build(tree, context(existing));

  const finished = (sut: FolderUploadCoordinator) => vi.waitFor(() => expect(sut.snapshot().status).toBe('finished'));

  it('creates every folder including empty ones and uploads the files when started', async () => {
    // Arrange
    const { sut, folders, service } = build();
    const plan = planOf(treeOf([['A'], ['A', 'B'], ['Empty']], [[['A', 'B'], 'f.txt', 4]]));

    // Act
    await sut.start(review(plan), 'merge');
    await finished(sut);

    // Assert
    expect(folders.ensurePath.mock.calls.map((call) => call[1])).toEqual([['A'], ['Empty'], ['A', 'B']]);
    expect(service.upload.mock.calls[0]?.[0].folderId).toBe('A/B');
    expect(sut.snapshot()).toMatchObject({ uploaded: 1, totalFiles: 1, totalBytes: 4, loadedBytes: 4 });
  });

  it('skips files that already exist and lists them when merging', async () => {
    // Arrange
    const { sut, folders, service } = build();
    folders.list.mockImplementation(async (id) => someContents({ folders: [], files: [aFile({ name: 'a.txt', folderId: id })] }));
    const plan = planOf(treeOf([['Photos']], [[['Photos'], 'a.txt'], [['Photos'], 'b.txt']]), ['photos']);

    // Act
    await sut.start(review(plan), 'merge');
    await finished(sut);

    // Assert
    expect(service.upload).toHaveBeenCalledTimes(1);
    expect(sut.snapshot().skipped).toEqual(['Photos/a.txt (already exists)']);
  });

  it('skips loose files that already exist in the target folder', async () => {
    // Arrange
    const { sut, folders, service } = build();
    folders.list.mockResolvedValue(someContents({ folders: [], files: [aFile({ name: 'loose.txt' })] }));
    const plan = planOf(treeOf([], [[[], 'loose.txt']]));

    // Act
    await sut.start(review(plan), 'merge');
    await finished(sut);

    // Assert
    expect(service.upload).not.toHaveBeenCalled();
    expect(sut.snapshot().skipped).toEqual(['loose.txt (already exists)']);
  });

  it('uploads into a numbered folder when keeping both', async () => {
    // Arrange
    const { sut, folders } = build();
    const plan = planOf(treeOf([['Photos']], [[['Photos'], 'a.txt']]), ['photos']);

    // Act
    await sut.start(review(plan), 'keepBoth');
    await finished(sut);

    // Assert
    expect(folders.ensurePath).toHaveBeenCalledWith('root', ['Photos (1)']);
  });

  it('lists invalid and hidden items as skipped when started', async () => {
    // Arrange
    const { sut } = build();
    const plan = planOf(treeOf([['Top']], [[['Top'], 'bad?.txt'], [['Top'], '.DS_Store'], [['Top'], 'ok.txt']]));

    // Act
    await sut.start(review(plan), 'merge');
    await finished(sut);

    // Assert
    expect(sut.snapshot().skipped).toEqual(['Top/bad?.txt: Name contains a forbidden character.', '1 hidden system file(s)']);
  });

  it('stops the whole upload with a message when the account is not approved', async () => {
    // Arrange
    const { sut, folders, service } = build();
    folders.ensurePath.mockRejectedValue(new StorageNotApprovedError('Waiting for approval.'));
    const plan = planOf(treeOf([['A']], [[['A'], 'a.txt']]));

    // Act
    await sut.start(review(plan), 'merge');
    await finished(sut);

    // Assert
    expect(service.upload).not.toHaveBeenCalled();
    expect(sut.snapshot().stopMessage).toBe('Waiting for approval.');
  });

  it('stops the whole upload when a file upload reports that the account is not approved', async () => {
    // Arrange
    const { sut, service } = build();
    service.upload.mockRejectedValue(new StorageNotApprovedError('Waiting for approval.'));
    const plan = planOf(treeOf([], [[[], 'a.txt'], [[], 'b.txt'], [[], 'c.txt'], [[], 'd.txt']]));

    // Act
    await sut.start(review(plan), 'merge');
    await vi.waitFor(() => expect(sut.snapshot().stopMessage).toBe('Waiting for approval.'));

    // Assert
    expect(sut.snapshot().status).toBe('finished');
  });

  it('records failed files and keeps uploading the others when a folder cannot be created', async () => {
    // Arrange
    const { sut, folders } = build();
    folders.ensurePath.mockResolvedValueOnce(aFolder({ id: 'Good' })).mockRejectedValueOnce(new ConflictError('A file has that name.'));
    const plan = planOf(treeOf([['Good'], ['Bad']], [[['Good'], 'a.txt'], [['Bad'], 'b.txt']]));

    // Act
    await sut.start(review(plan), 'merge');
    await finished(sut);

    // Assert
    expect(sut.snapshot().failed).toEqual([{ name: 'b.txt', message: 'A file has that name.' }]);
    expect(sut.snapshot().uploaded).toBe(1);
  });

  it('creates the folders again and uploads the files when failed files are retried', async () => {
    // Arrange
    const { sut, folders, service } = build();
    folders.ensurePath.mockRejectedValueOnce(new NetworkError('down'));
    await sut.start(review(planOf(treeOf([['A']], [[['A'], 'a.txt']]))), 'merge');
    await finished(sut);

    // Act
    await sut.retry();
    await vi.waitFor(() => expect(sut.snapshot().uploaded).toBe(1));

    // Assert
    expect(service.upload).toHaveBeenCalledTimes(1);
    expect(sut.snapshot().failed).toEqual([]);
  });

  it('retries failed uploads when retry is requested', async () => {
    // Arrange
    const { sut, service, emit } = build();
    service.upload.mockImplementationOnce(async (request) => {
      emit({ id: request.id, folderId: 'root', fileName: 'a.txt', loadedBytes: 0, totalBytes: 1, status: 'failed', message: 'down' });
      throw new NetworkError('down');
    });
    await sut.start(review(planOf(treeOf([], [[[], 'a.txt']]))), 'merge');
    await vi.waitFor(() => expect(sut.snapshot().failed).toHaveLength(1));

    // Act
    await sut.retry();
    await vi.waitFor(() => expect(sut.snapshot().uploaded).toBe(1));

    // Assert
    expect(sut.snapshot().failed).toEqual([]);
  });

  it('cancels queued and running uploads when cancelled', async () => {
    // Arrange
    const { sut, service } = build();
    service.upload.mockReturnValue(new Promise(() => undefined));
    await sut.start(review(planOf(treeOf([], [[[], 'a.txt'], [[], 'b.txt']]))), 'merge');

    // Act
    sut.cancel();

    // Assert
    expect(sut.snapshot()).toMatchObject({ status: 'finished', cancelled: 2, stopMessage: null });
  });

  it('returns to idle when dismissed after finishing', async () => {
    // Arrange
    const { sut } = build();
    await sut.start(review(planOf(treeOf([], [[[], 'a.txt']]))), 'merge');
    await finished(sut);

    // Act
    sut.dismiss();

    // Assert
    expect(sut.snapshot()).toMatchObject({ status: 'idle', totalFiles: 0, uploaded: 0 });
  });

  it('starts a fresh run when a finished run exists and another is started', async () => {
    // Arrange
    const { sut } = build();
    await sut.start(review(planOf(treeOf([], [[[], 'a.txt']]))), 'merge');
    await finished(sut);

    // Act
    await sut.start(review(planOf(treeOf([], [[[], 'b.txt'], [[], 'c.txt']]))), 'merge');
    await finished(sut);

    // Assert
    expect(sut.snapshot()).toMatchObject({ totalFiles: 2, uploaded: 2 });
  });

  it('builds a plan from the target folder contents when planning', async () => {
    // Arrange
    const { sut, folders } = build();
    folders.list.mockResolvedValue(someContents({ folders: [aFolder({ name: 'Photos' })], files: [aFile({ name: 'x.txt' })] }));

    // Act
    const planned = await sut.plan(treeOf([['photos']], []), 'root');

    // Assert
    expect(planned.plan.conflicts).toEqual(['photos']);
    expect(planned.takenNames).toEqual(['Photos', 'x.txt']);
  });

  it('flags the quota when the quota source reports too little space', async () => {
    // Arrange
    const { sut } = build({ remainingBytes: () => Promise.resolve(1) });

    // Act
    const planned = await sut.plan(treeOf([], [[[], 'big.bin', 10]]), 'root');

    // Assert
    expect(planned.plan.quotaExceeded).toBe(true);
  });

  it('notifies subscribers when the state changes', async () => {
    // Arrange
    const { sut } = build();
    const listener = vi.fn();
    sut.subscribe(listener);

    // Act
    await sut.start(review(planOf(treeOf([], [[[], 'a.txt']]))), 'merge');

    // Assert
    expect(listener).toHaveBeenCalled();
  });
});
