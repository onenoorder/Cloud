import type { FolderUploadState } from '../api/upload/folderUploadTypes';
import { ItemFormatter } from './ItemFormatter';

const sizes = new ItemFormatter();

const TITLES: Record<FolderUploadState['status'], string> = {
  idle: '',
  preparing: 'Preparing upload…',
  uploading: 'Uploading…',
  finished: 'Upload finished',
};

export class UploadStateFormatter {
  title(state: FolderUploadState): string {
    return TITLES[state.status];
  }

  percent(state: FolderUploadState): number {
    return state.totalBytes === 0 ? 0 : Math.round((state.loadedBytes / state.totalBytes) * 100);
  }

  progress(state: FolderUploadState): string {
    const bytes = `${sizes.size(state.loadedBytes)} of ${sizes.size(state.totalBytes)}`;
    return `${bytes} · ${state.uploaded} of ${state.totalFiles} files`;
  }

  summary(state: FolderUploadState): string {
    const parts = [`${state.uploaded} uploaded`, `${state.skipped.length} skipped`, `${state.failed.length} failed`];
    return state.cancelled > 0 ? [...parts, `${state.cancelled} cancelled`].join(' · ') : parts.join(' · ');
  }

  preview(lines: readonly string[], limit: number): readonly string[] {
    const extra = lines.length - limit;
    return extra > 0 ? [...lines.slice(0, limit), `and ${extra} more`] : lines;
  }
}
