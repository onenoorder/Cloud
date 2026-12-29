import { CancelledError } from '../../errors/EpicCloudError';
import { errorMessageOf } from '../../errors/ErrorMessageResolver';
import type { FileUploadApi } from '../contracts';
import type { FileItemModel, UploadSessionModel } from '../models';
import { Subject } from '../Subject';
import type { Unsubscribe } from '../Subject';
import type { ChunkReader, Hasher, HasherFactory } from './Hasher';
import { RetryPolicy } from './RetryPolicy';
import type { UploadProgress, UploadRequest, UploadService, UploadStatus } from './uploadTypes';

const FALLBACK_CONTENT_TYPE = 'application/octet-stream';

interface UploadContext {
  readonly request: UploadRequest;
  readonly session: UploadSessionModel;
  readonly hasher: Hasher;
  readonly signal?: AbortSignal;
}

export class UploadManager implements UploadService {
  private readonly progress = new Subject<UploadProgress>();

  constructor(
    private readonly api: FileUploadApi,
    private readonly retry: RetryPolicy,
    private readonly reader: ChunkReader,
    private readonly createHasher: HasherFactory,
  ) {}

  subscribe(listener: (progress: UploadProgress) => void): Unsubscribe {
    return this.progress.subscribe(listener);
  }

  upload(request: UploadRequest, signal?: AbortSignal): Promise<FileItemModel> {
    return this.perform(request, signal).catch((error: unknown) => this.fail(request, error));
  }

  private async fail(request: UploadRequest, error: unknown): Promise<never> {
    this.reportFailure(request, error);
    throw error;
  }

  private async perform(request: UploadRequest, signal?: AbortSignal): Promise<FileItemModel> {
    this.ensureActive(signal);
    const session = await this.api.startUpload(this.paramsOf(request), signal);
    const context: UploadContext = { request, session, hasher: this.createHasher(), signal };
    await this.sendChunks(context);
    return this.complete(context);
  }

  private paramsOf(request: UploadRequest) {
    const { file, folderId } = request;
    return { folderId, name: file.name, size: file.size, contentType: file.type || FALLBACK_CONTENT_TYPE };
  }

  private async sendChunks(context: UploadContext): Promise<void> {
    const step = Math.max(1, context.session.chunkSize);
    for (let offset = 0; offset < context.request.file.size; offset += step) {
      await this.sendChunk(context, offset, step);
    }
  }

  private async sendChunk(context: UploadContext, offset: number, step: number): Promise<void> {
    this.ensureActive(context.signal);
    const data = await this.reader.read(context.request.file, offset, offset + step);
    context.hasher.update(data);
    await this.retry.execute(() => this.api.uploadChunk(context.session.sessionId, offset, data, context.signal));
    this.emit(context.request, offset + data.length, 'uploading');
  }

  private async complete(context: UploadContext): Promise<FileItemModel> {
    const hash = context.hasher.digestHex();
    const file = await this.api.completeUpload(context.session.sessionId, hash, context.signal);
    this.emit(context.request, context.request.file.size, 'done');
    return file;
  }

  private ensureActive(signal?: AbortSignal): void {
    if (signal?.aborted) {
      throw new CancelledError('The upload was cancelled.');
    }
  }

  private reportFailure(request: UploadRequest, error: unknown): void {
    const status: UploadStatus = error instanceof CancelledError ? 'cancelled' : 'failed';
    this.emit(request, 0, status, errorMessageOf(error));
  }

  private emit(request: UploadRequest, loadedBytes: number, status: UploadStatus, message: string | null = null): void {
    const { id, file, folderId } = request;
    this.progress.notify({ id, folderId, fileName: file.name, loadedBytes, totalBytes: file.size, status, message });
  }
}
