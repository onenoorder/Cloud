import type { FileChunk } from '../gen/files_pb';
import { FileItemMapper } from './mappers';
import type { DownloadedFile, FileItemModel } from './models';

const FALLBACK_CONTENT_TYPE = 'application/octet-stream';

export class DownloadCollector {
  private readonly parts: Uint8Array[] = [];
  private file: FileItemModel | null = null;

  constructor(private readonly mapper: FileItemMapper) {}

  accept(chunk: FileChunk): void {
    this.file = chunk.file === undefined ? this.file : this.mapper.toModel(chunk.file);
    this.parts.push(chunk.data);
  }

  result(): DownloadedFile {
    const type = this.file?.contentType || FALLBACK_CONTENT_TYPE;
    return { file: this.file, blob: new Blob(this.parts as BlobPart[], { type }) };
  }
}
