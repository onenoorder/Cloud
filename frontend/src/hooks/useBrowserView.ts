import { useMemo } from 'react';
import { useOutletContext, useParams } from 'react-router-dom';
import type { ShellContext } from '../components/AppShell';
import type { FolderContents } from '../api/models';
import { BrowserItemMapper, ItemNameFilter } from './browserItems';
import { useDebouncedValue } from './useDebouncedValue';
import { useFolderContents } from './useFolderContents';
import { useFolderPath } from './useFolderPath';

const FILTER_DEBOUNCE_MS = 200;
const mapper = new BrowserItemMapper();
const nameFilter = new ItemNameFilter();

function useFilteredItems(contents: FolderContents | undefined) {
  const query = useDebouncedValue(useOutletContext<ShellContext>().filter, FILTER_DEBOUNCE_MS);
  return useMemo(() => nameFilter.apply(contents === undefined ? [] : mapper.fromContents(contents), query), [contents, query]);
}

export function useBrowserView() {
  const { folderId, contents, isLoading, error } = useFolderContents(useParams().folderId);
  const items = useFilteredItems(contents);
  const chain = useFolderPath(folderId).data ?? [];
  return { folderId, items, chain, isLoading, error };
}
