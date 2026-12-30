import type { UploadProgress } from './uploadTypes';
import type { FolderUploadState, FolderUploadStatus, TreeFile } from './folderUploadTypes';

export interface PrepFailure {
  readonly entry: TreeFile;
  readonly message: string;
}

export interface RunData {
  readonly started: boolean;
  readonly preparing: boolean;
  readonly skipped: readonly string[];
  readonly prepFailed: readonly PrepFailure[];
  readonly stopMessage: string | null;
}

export const IDLE_RUN: RunData = { started: false, preparing: false, skipped: [], prepFailed: [], stopMessage: null };

const sum = (items: readonly UploadProgress[], pick: (item: UploadProgress) => number): number => items.reduce((total, item) => total + pick(item), 0);

const countOf = (items: readonly UploadProgress[], status: UploadProgress['status']): number => items.filter((item) => item.status === status).length;

export class FolderUploadStateComposer {
  compose(items: readonly UploadProgress[], run: RunData): FolderUploadState {
    return {
      status: this.statusOf(items, run),
      totalFiles: items.length + run.prepFailed.length,
      totalBytes: sum(items, (item) => item.totalBytes),
      loadedBytes: sum(items, (item) => item.loadedBytes),
      ...this.outcomes(items, run),
    };
  }

  private outcomes(items: readonly UploadProgress[], run: RunData): Pick<FolderUploadState, 'uploaded' | 'cancelled' | 'skipped' | 'failed' | 'stopMessage'> {
    const failedItems = items.filter((item) => item.status === 'failed').map((item) => ({ name: item.fileName, message: item.message ?? '' }));
    const failed = [...failedItems, ...run.prepFailed.map((f) => ({ name: f.entry.file.name, message: f.message }))];
    return { uploaded: countOf(items, 'done'), cancelled: countOf(items, 'cancelled'), skipped: run.skipped, failed, stopMessage: run.stopMessage };
  }

  private statusOf(items: readonly UploadProgress[], run: RunData): FolderUploadStatus {
    const working = items.some((item) => item.status === 'queued' || item.status === 'uploading');
    const statuses: [boolean, FolderUploadStatus][] = [[!run.started, 'idle'], [run.preparing, 'preparing'], [working, 'uploading']];
    return statuses.find(([matches]) => matches)?.[1] ?? 'finished';
  }
}
