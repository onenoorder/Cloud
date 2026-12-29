import type { FileItemModel } from '../models';
import type { Unsubscribe } from '../Subject';

export type UploadStatus = 'queued' | 'uploading' | 'done' | 'failed' | 'cancelled';

export interface UploadRequest {
  readonly id: string;
  readonly file: File;
  readonly folderId: string;
}

export interface UploadProgress {
  readonly id: string;
  readonly fileName: string;
  readonly folderId: string;
  readonly loadedBytes: number;
  readonly totalBytes: number;
  readonly status: UploadStatus;
  readonly message: string | null;
}

export interface UploadService {
  upload(request: UploadRequest, signal?: AbortSignal): Promise<FileItemModel>;
  subscribe(listener: (progress: UploadProgress) => void): Unsubscribe;
}
