export type FolderPath = readonly string[];

export interface TreeFile {
  readonly dir: FolderPath;
  readonly file: File;
}

export interface FolderTree {
  readonly dirs: readonly FolderPath[];
  readonly files: readonly TreeFile[];
}

export interface PlanIssue {
  readonly path: string;
  readonly reason: string;
}

export interface UploadPlan {
  readonly dirs: readonly FolderPath[];
  readonly files: readonly TreeFile[];
  readonly invalid: readonly PlanIssue[];
  readonly hiddenSkipped: number;
  readonly totalBytes: number;
  readonly quotaExceeded: boolean;
  readonly conflicts: readonly string[];
}

export interface PlanReview {
  readonly plan: UploadPlan;
  readonly targetFolderId: string;
  readonly takenNames: readonly string[];
}

export type ConflictMode = 'merge' | 'keepBoth';

export interface FailedFile {
  readonly name: string;
  readonly message: string;
}

export type FolderUploadStatus = 'idle' | 'preparing' | 'uploading' | 'finished';

export interface FolderUploadState {
  readonly status: FolderUploadStatus;
  readonly totalFiles: number;
  readonly totalBytes: number;
  readonly loadedBytes: number;
  readonly uploaded: number;
  readonly cancelled: number;
  readonly skipped: readonly string[];
  readonly failed: readonly FailedFile[];
  readonly stopMessage: string | null;
}

export const EMPTY_TREE: FolderTree = { dirs: [], files: [] };

export const pathKey = (path: FolderPath): string => path.join('/');

export const startsWithPath = (path: FolderPath, prefix: FolderPath): boolean => prefix.every((segment, index) => path[index] === segment);
