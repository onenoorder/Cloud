import { create } from '@bufbuild/protobuf';
import { timestampDate } from '@bufbuild/protobuf/wkt';
import type { Timestamp } from '@bufbuild/protobuf/wkt';
import type { AuthResponse } from '../gen/auth_pb';
import type { FileItem } from '../gen/files_pb';
import { FolderSchema } from '../gen/folders_pb';
import type { Folder, FolderContent } from '../gen/folders_pb';
import type { AuthSession, FileItemModel, FolderContents, FolderModel } from './models';

const toDate = (timestamp: Timestamp | undefined): Date | null => (timestamp === undefined ? null : timestampDate(timestamp));

export class FolderMapper {
  toModel(folder: Folder): FolderModel {
    return { id: folder.id, parentId: folder.parentId === '' ? null : folder.parentId, name: folder.name, isRoot: folder.isRoot };
  }
}

export class FileItemMapper {
  toModel(file: FileItem): FileItemModel {
    return { id: file.id, folderId: file.folderId, name: file.name, size: Number(file.size), contentType: file.contentType, ...this.hashAndDate(file) };
  }

  private hashAndDate(file: FileItem): Pick<FileItemModel, 'sha3256' | 'modifiedAt'> {
    return { sha3256: file.sha3256, modifiedAt: toDate(file.modifiedAt) };
  }
}

export class FolderContentsMapper {
  constructor(
    private readonly folders: FolderMapper,
    private readonly files: FileItemMapper,
  ) {}

  toModel(content: FolderContent): FolderContents {
    return {
      folder: this.folders.toModel(content.folder ?? create(FolderSchema)),
      folders: content.folders.map((f) => this.folders.toModel(f)),
      files: content.files.map((f) => this.files.toModel(f)),
    };
  }
}

export class AuthSessionMapper {
  toModel(response: AuthResponse): AuthSession {
    return {
      accessToken: response.accessToken,
      refreshToken: response.refreshToken,
      expiresAt: toDate(response.accessTokenExpiresAt),
      userName: response.userName,
    };
  }
}
