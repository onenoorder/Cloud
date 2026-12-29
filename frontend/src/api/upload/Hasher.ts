import { sha3_256 } from '@noble/hashes/sha3.js';
import { bytesToHex } from '@noble/hashes/utils.js';
import { UnknownApiError } from '../../errors/EpicCloudError';

export interface Hasher {
  update(data: Uint8Array): void;
  digestHex(): string;
}

export type HasherFactory = () => Hasher;

export class Sha3Hasher implements Hasher {
  private readonly hash = sha3_256.create();

  update(data: Uint8Array): void {
    this.hash.update(data);
  }

  digestHex(): string {
    return bytesToHex(this.hash.digest());
  }
}

export const createSha3Hasher: HasherFactory = () => new Sha3Hasher();

export interface ChunkReader {
  read(source: Blob, start: number, end: number): Promise<Uint8Array>;
}

export class BlobChunkReader implements ChunkReader {
  async read(source: Blob, start: number, end: number): Promise<Uint8Array> {
    return new Uint8Array(await this.readBuffer(source.slice(start, end)));
  }

  private readBuffer(blob: Blob): Promise<ArrayBuffer> {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => resolve(reader.result as ArrayBuffer);
      reader.onerror = () => reject(new UnknownApiError('The file could not be read.', { cause: reader.error }));
      reader.readAsArrayBuffer(blob);
    });
  }
}
