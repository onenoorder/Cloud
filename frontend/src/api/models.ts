export interface FolderModel {
  readonly id: string;
  readonly parentId: string | null;
  readonly name: string;
  readonly isRoot: boolean;
}

export interface FileItemModel {
  readonly id: string;
  readonly folderId: string;
  readonly name: string;
  readonly size: number;
  readonly contentType: string;
  readonly sha3256: string;
  readonly modifiedAt: Date | null;
}

export interface FolderContents {
  readonly folder: FolderModel;
  readonly folders: readonly FolderModel[];
  readonly files: readonly FileItemModel[];
}

export interface AuthSession {
  readonly accessToken: string;
  readonly refreshToken: string;
  readonly expiresAt: Date | null;
  readonly userName: string;
}

export interface UploadSessionModel {
  readonly sessionId: string;
  readonly chunkSize: number;
}

export interface StartUploadParams {
  readonly folderId: string;
  readonly name: string;
  readonly size: number;
  readonly contentType: string;
}

export interface DownloadedFile {
  readonly file: FileItemModel | null;
  readonly blob: Blob;
}
