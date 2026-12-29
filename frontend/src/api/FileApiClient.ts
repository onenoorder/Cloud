import type { Client } from '@connectrpc/connect';
import type { FileChunk, FileService } from '../gen/files_pb';
import { ApiCallGuard } from './ApiCallGuard';
import type { FileApi } from './contracts';
import { DownloadCollector } from './DownloadCollector';
import { FileItemMapper } from './mappers';
import type { DownloadedFile, FileItemModel, StartUploadParams, UploadSessionModel } from './models';

export class FileApiClient implements FileApi {
  constructor(
    private readonly client: Client<typeof FileService>,
    private readonly guard: ApiCallGuard,
    private readonly mapper: FileItemMapper,
  ) {}

  startUpload(params: StartUploadParams, signal?: AbortSignal): Promise<UploadSessionModel> {
    return this.guard.run(() => this.requestStart(params, signal));
  }

  uploadChunk(sessionId: string, offset: number, data: Uint8Array, signal?: AbortSignal): Promise<number> {
    return this.guard.run(() => this.requestChunk(sessionId, offset, data, signal));
  }

  completeUpload(sessionId: string, sha3256: string, signal?: AbortSignal): Promise<FileItemModel> {
    return this.guard.run(async () => this.mapper.toModel(await this.client.completeUpload({ sessionId, sha3256 }, { signal })));
  }

  download(fileId: string, signal?: AbortSignal): Promise<DownloadedFile> {
    return this.guard.run(() => this.collect(fileId, signal));
  }

  rename(fileId: string, newName: string): Promise<FileItemModel> {
    return this.guard.run(async () => this.mapper.toModel(await this.client.renameFile({ fileId, newName })));
  }

  move(fileId: string, newFolderId: string): Promise<FileItemModel> {
    return this.guard.run(async () => this.mapper.toModel(await this.client.moveFile({ fileId, newFolderId })));
  }

  async remove(fileId: string): Promise<void> {
    await this.guard.run(() => this.client.deleteFile({ fileId }));
  }

  private async requestStart(params: StartUploadParams, signal?: AbortSignal): Promise<UploadSessionModel> {
    const session = await this.client.startUpload({ ...params, size: BigInt(params.size) }, { signal });
    return { sessionId: session.sessionId, chunkSize: session.chunkSize };
  }

  private async requestChunk(sessionId: string, offset: number, data: Uint8Array, signal?: AbortSignal): Promise<number> {
    const response = await this.client.uploadChunk({ sessionId, offset: BigInt(offset), data }, { signal });
    return Number(response.receivedBytes);
  }

  private async collect(fileId: string, signal?: AbortSignal): Promise<DownloadedFile> {
    const collector = new DownloadCollector(this.mapper);
    await this.drain(this.client.download({ fileId }, { signal }), collector);
    return collector.result();
  }

  private async drain(stream: AsyncIterable<FileChunk>, collector: DownloadCollector): Promise<void> {
    for await (const chunk of stream) {
      collector.accept(chunk);
    }
  }
}
