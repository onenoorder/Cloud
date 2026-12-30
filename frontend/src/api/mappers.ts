import { create } from '@bufbuild/protobuf';
import { timestampDate } from '@bufbuild/protobuf/wkt';
import type { Timestamp } from '@bufbuild/protobuf/wkt';
import type { UserSummary } from '../gen/admin_pb';
import { UserRole } from '../gen/auth_pb';
import type { AuthResponse, CurrentUser } from '../gen/auth_pb';
import type { FileItem } from '../gen/files_pb';
import { FolderSchema } from '../gen/folders_pb';
import type { Folder, FolderContent } from '../gen/folders_pb';
import type { AuthSession, CurrentUserModel, FileItemModel, FolderContents, FolderModel, UserSummaryModel } from './models';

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

export class CurrentUserMapper {
  toModel(user: CurrentUser): CurrentUserModel {
    const role = user.role === UserRole.ADMIN ? 'admin' : 'user';
    return { userName: user.userName, role, storageApproved: user.storageApproved, mustChangePassword: user.mustChangePassword };
  }
}

export class UserSummaryMapper {
  toModel(user: UserSummary): UserSummaryModel {
    return { id: user.id, userName: user.userName, storageApproved: user.storageApproved, ...this.usage(user) };
  }

  private usage(user: UserSummary): Pick<UserSummaryModel, 'usedBytes' | 'quotaBytes' | 'createdAt'> {
    return { usedBytes: Number(user.usedBytes), quotaBytes: Number(user.quotaBytes), createdAt: toDate(user.createdAt) };
  }
}
