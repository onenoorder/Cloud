import type {
  AuthSession,
  CurrentUserModel,
  DownloadedFile,
  FileItemModel,
  FolderContents,
  FolderModel,
  StartUploadParams,
  UploadSessionModel,
  UserSummaryModel,
} from './models';

export interface AuthApi {
  login(userName: string, password: string): Promise<AuthSession>;
  register(userName: string, password: string): Promise<AuthSession>;
  refreshToken(refreshToken: string): Promise<AuthSession>;
  logout(refreshToken: string): Promise<void>;
  changePassword(currentPassword: string, newPassword: string): Promise<void>;
  getCurrentUser(): Promise<CurrentUserModel>;
}

export interface AdminApi {
  listUsers(): Promise<readonly UserSummaryModel[]>;
  setStorageAccess(userId: string, approved: boolean): Promise<UserSummaryModel>;
  setQuota(userId: string, quotaBytes: number): Promise<UserSummaryModel>;
  deleteUser(userId: string): Promise<void>;
}

export interface FolderApi {
  getRoot(): Promise<FolderModel>;
  list(folderId: string): Promise<FolderContents>;
  create(parentId: string, name: string): Promise<FolderModel>;
  ensurePath(parentId: string, segments: readonly string[]): Promise<FolderModel>;
  rename(folderId: string, newName: string): Promise<FolderModel>;
  move(folderId: string, newParentId: string): Promise<FolderModel>;
  remove(folderId: string): Promise<void>;
}

export interface FileUploadApi {
  startUpload(params: StartUploadParams, signal?: AbortSignal): Promise<UploadSessionModel>;
  uploadChunk(sessionId: string, offset: number, data: Uint8Array, signal?: AbortSignal): Promise<number>;
  completeUpload(sessionId: string, sha3256: string, signal?: AbortSignal): Promise<FileItemModel>;
}

export interface FileApi extends FileUploadApi {
  rename(fileId: string, newName: string): Promise<FileItemModel>;
  move(fileId: string, newFolderId: string): Promise<FileItemModel>;
  remove(fileId: string): Promise<void>;
  download(fileId: string, signal?: AbortSignal): Promise<DownloadedFile>;
}

export interface FileSaver {
  save(blob: Blob, fileName: string): void;
}
