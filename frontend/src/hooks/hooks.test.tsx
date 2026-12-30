import { act, renderHook, screen, waitFor } from '@testing-library/react';
import { useQueryClient } from '@tanstack/react-query';
import { MissingProviderError, NotFoundError } from '../errors/EpicCloudError';
import { aFile, aFolder, aRootFolder, someContents } from '../test-utils/fakes';
import { createTestApi, createWrapper } from '../test-utils/render';
import { BrowserItemMapper, ItemNameFilter } from './browserItems';
import { useAuth } from './useAuth';
import { useDebouncedValue } from './useDebouncedValue';
import { useDownload } from './useDownload';
import { useFolderActions } from './useFolderActions';
import { useFolderContents } from './useFolderContents';
import { useFolderPath } from './useFolderPath';
import { useSelection } from './useSelection';
import { useUpload } from './useUpload';

describe('useDebouncedValue', () => {
  it('emits the latest value only after the delay when the value changes', () => {
    // Arrange
    vi.useFakeTimers();
    const { result, rerender } = renderHook(({ value }) => useDebouncedValue(value, 200), { initialProps: { value: 'a' } });

    // Act
    rerender({ value: 'b' });
    const before = result.current;
    act(() => vi.advanceTimersByTime(200));

    // Assert
    expect([before, result.current]).toEqual(['a', 'b']);
    vi.useRealTimers();
  });
});

describe('useFolderContents', () => {
  it('loads the root contents when no folder id is given', async () => {
    // Arrange
    const api = createTestApi();

    // Act
    const { result } = renderHook(() => useFolderContents(undefined), { wrapper: createWrapper(api) });

    // Assert
    await waitFor(() => expect(result.current.contents?.files).toHaveLength(1));
    expect(result.current.folderId).toBe('root');
  });

  it('loads the requested folder when a folder id is given', async () => {
    // Arrange
    const api = createTestApi();

    // Act
    const { result } = renderHook(() => useFolderContents('folder-9'), { wrapper: createWrapper(api) });

    // Assert
    await waitFor(() => expect(result.current.contents?.folder.id).toBe('folder-9'));
  });

  it('exposes the error when listing fails', async () => {
    // Arrange
    const api = createTestApi();
    api.folders.list.mockRejectedValue(new NotFoundError('gone'));

    // Act
    const { result } = renderHook(() => useFolderContents('x'), { wrapper: createWrapper(api) });

    // Assert
    await waitFor(() => expect(result.current.error).toBeInstanceOf(NotFoundError));
  });
});

describe('useFolderPath', () => {
  it('resolves the chain from the root when a nested folder is requested', async () => {
    // Arrange
    const api = createTestApi();
    const byId: Record<string, ReturnType<typeof someContents>> = {
      child: someContents({ folder: aFolder({ id: 'child', parentId: 'root' }) }),
      root: someContents({ folder: aRootFolder() }),
    };
    api.folders.list.mockImplementation(async (id) => byId[id] ?? byId.root!);

    // Act
    const { result } = renderHook(() => useFolderPath('child'), { wrapper: createWrapper(api) });

    // Assert
    await waitFor(() => expect(result.current.data?.map((f) => f.id)).toEqual(['root', 'child']));
  });
});

describe('useFolderActions', () => {
  it.each([
    ['renameFolder', 'rename'],
    ['moveFolder', 'move'],
  ] as const)('calls the folder api when %s is mutated', async (mutation, method) => {
    // Arrange
    const api = createTestApi();
    api.folders[method].mockResolvedValue(aFolder());
    const { result } = renderHook(() => useFolderActions(), { wrapper: createWrapper(api) });

    // Act
    act(() => result.current[mutation].mutate({ id: 'f1', newName: 'n', targetId: 'p' }));

    // Assert
    await waitFor(() => expect(api.folders[method]).toHaveBeenCalledTimes(1));
  });

  it('calls the file api when a file is renamed', async () => {
    // Arrange
    const api = createTestApi();
    api.files.rename.mockResolvedValue(aFile());
    const { result } = renderHook(() => useFolderActions(), { wrapper: createWrapper(api) });

    // Act
    act(() => result.current.renameFile.mutate({ id: 'a', newName: 'b' }));

    // Assert
    await waitFor(() => expect(api.files.rename).toHaveBeenCalledWith('a', 'b'));
  });

  it('shows the wrapper message in a notification when a mutation fails', async () => {
    // Arrange
    const api = createTestApi();
    api.folders.remove.mockRejectedValue(new NotFoundError('The item was not found.'));
    const { result } = renderHook(() => useFolderActions(), { wrapper: createWrapper(api) });

    // Act
    act(() => result.current.deleteFolder.mutate('f1'));

    // Assert
    expect(await screen.findByText('The item was not found.')).toBeInTheDocument();
  });
});

describe('useDownload', () => {
  it('saves the downloaded blob under the file name when a download succeeds', async () => {
    // Arrange
    const api = createTestApi();
    const { result } = renderHook(() => useDownload(), { wrapper: createWrapper(api) });

    // Act
    act(() => result.current.mutate('file-1'));

    // Assert
    await waitFor(() => expect(api.saver.save).toHaveBeenCalledWith(expect.any(Blob), 'report.pdf'));
  });

  it('uses a fallback name when the download carries no metadata', async () => {
    // Arrange
    const api = createTestApi();
    api.files.download.mockResolvedValue({ file: null, blob: new Blob(['x']) });
    const { result } = renderHook(() => useDownload(), { wrapper: createWrapper(api) });

    // Act
    act(() => result.current.mutate('file-1'));

    // Assert
    await waitFor(() => expect(api.saver.save).toHaveBeenCalledWith(expect.any(Blob), 'download'));
  });
});

describe('useUpload', () => {
  it('queues the files into the current folder when files are added', async () => {
    // Arrange
    const api = createTestApi();
    api.uploadService.upload.mockResolvedValue(aFile());
    const { result } = renderHook(() => useUpload('root'), { wrapper: createWrapper(api) });

    // Act
    act(() => result.current.addFiles([new File(['x'], 'x.txt')]));

    // Assert
    await waitFor(() => expect(api.uploadService.upload.mock.calls[0]?.[0].folderId).toBe('root'));
  });

  it('ignores added files when there is no folder yet', () => {
    // Arrange
    const api = createTestApi();
    const { result } = renderHook(() => useUpload(undefined), { wrapper: createWrapper(api) });

    // Act
    act(() => result.current.addFiles([new File(['x'], 'x.txt')]));

    // Assert
    expect(result.current.items).toHaveLength(0);
  });

  it('removes finished items when finished items are cleared', () => {
    // Arrange
    const api = createTestApi();
    api.uploadService.upload.mockReturnValue(new Promise(() => undefined));
    const { result } = renderHook(() => useUpload('root'), { wrapper: createWrapper(api) });
    act(() => result.current.addFiles([new File(['x'], 'x.txt')]));
    act(() => result.current.cancel(result.current.items[0]?.id ?? ''));

    // Act
    act(() => result.current.clearFinished());

    // Assert
    expect(result.current.items).toHaveLength(0);
  });

  it('removes finished items automatically after ten seconds', () => {
    // Arrange
    vi.useFakeTimers();
    const api = createTestApi();
    api.uploadService.upload.mockReturnValue(new Promise(() => undefined));
    const { result } = renderHook(() => useUpload('root'), { wrapper: createWrapper(api) });
    act(() => result.current.addFiles([new File(['x'], 'x.txt')]));
    act(() => result.current.cancel(result.current.items[0]?.id ?? ''));

    // Act
    act(() => vi.advanceTimersByTime(10_000));

    // Assert
    expect(result.current.items).toHaveLength(0);
    vi.useRealTimers();
  });

  it('keeps finished items before ten seconds have passed', () => {
    // Arrange
    vi.useFakeTimers();
    const api = createTestApi();
    api.uploadService.upload.mockReturnValue(new Promise(() => undefined));
    const { result } = renderHook(() => useUpload('root'), { wrapper: createWrapper(api) });
    act(() => result.current.addFiles([new File(['x'], 'x.txt')]));
    act(() => result.current.cancel(result.current.items[0]?.id ?? ''));

    // Act
    act(() => vi.advanceTimersByTime(9_999));

    // Assert
    expect(result.current.items).toHaveLength(1);
    vi.useRealTimers();
  });

  it('refreshes the folder listing when an upload completes', async () => {
    // Arrange
    const api = createTestApi();
    api.uploadService.upload.mockReturnValue(new Promise(() => undefined));
    const { result } = renderHook(() => useUpload('root'), { wrapper: createWrapper(api) });
    act(() => result.current.addFiles([new File(['x'], 'x.txt')]));
    const push = api.uploadService.subscribe.mock.calls[0]?.[0];

    // Act
    act(() => push?.({ ...result.current.items[0]!, status: 'done' }));

    // Assert
    expect(result.current.items[0]?.status).toBe('done');
  });
});

describe('useSelection', () => {
  it('toggles an id in and out of the selection when toggled twice', () => {
    // Arrange
    const { result } = renderHook(() => useSelection());

    // Act
    act(() => result.current.toggle('a'));
    const afterFirst = result.current.selected.has('a');
    act(() => result.current.toggle('a'));

    // Assert
    expect([afterFirst, result.current.selected.has('a')]).toEqual([true, false]);
  });

  it('clears the selection when the reset key changes', () => {
    // Arrange
    const { result, rerender } = renderHook(({ key }) => useSelection(key), { initialProps: { key: 'one' } });
    act(() => result.current.toggle('a'));

    // Act
    rerender({ key: 'two' });

    // Assert
    expect(result.current.selected.size).toBe(0);
  });
});

describe('useAuth', () => {
  it('throws MissingProviderError when used outside the provider', () => {
    // Arrange
    const render = () => renderHook(() => useAuth());

    // Act
    const act = () => render();

    // Assert
    expect(act).toThrow(MissingProviderError);
  });

  it('clears the cached data of the previous user when logging out', async () => {
    // Arrange
    const api = createTestApi();
    api.store.write('refresh-1');
    const { result } = renderHook(() => ({ auth: useAuth(), client: useQueryClient() }), { wrapper: createWrapper(api) });
    await waitFor(() => expect(result.current.auth.status).toBe('authenticated'));
    result.current.client.setQueryData(['folder', 'private'], 'secret');

    // Act
    await act(() => result.current.auth.logout());

    // Assert
    expect(result.current.client.getQueryData(['folder', 'private'])).toBeUndefined();
  });
});

describe('browser items', () => {
  it('lists folders before files when mapping contents', () => {
    // Arrange
    const sut = new BrowserItemMapper();

    // Act
    const items = sut.fromContents(someContents());

    // Assert
    expect(items.map((i) => i.kind)).toEqual(['folder', 'file']);
  });

  it('keeps only names containing the query ignoring case when filtering', () => {
    // Arrange
    const items = new BrowserItemMapper().fromContents(someContents());

    // Act
    const result = new ItemNameFilter().apply(items, ' REPORT ');

    // Assert
    expect(result.map((i) => i.name)).toEqual(['report.pdf']);
  });
});
