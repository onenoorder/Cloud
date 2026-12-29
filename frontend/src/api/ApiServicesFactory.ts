import { createClient } from '@connectrpc/connect';
import { AuthService } from '../gen/auth_pb';
import { FileService } from '../gen/files_pb';
import { FolderService } from '../gen/folders_pb';
import { ConnectErrorTranslator } from '../errors/ConnectErrorTranslator';
import { ApiCallGuard } from './ApiCallGuard';
import { AuthApiClient } from './AuthApiClient';
import { AuthInterceptor } from './AuthInterceptor';
import { BrowserFileSaver } from './BrowserFileSaver';
import type { FileApi, FileSaver, FolderApi } from './contracts';
import { FileApiClient } from './FileApiClient';
import { FolderApiClient } from './FolderApiClient';
import { AuthSessionMapper, FileItemMapper, FolderContentsMapper, FolderMapper } from './mappers';
import { SessionManager } from './SessionManager';
import { TokenRefresher } from './TokenRefresher';
import { TokenStore } from './TokenStore';
import type { RefreshTokenStore } from './TokenStore';
import { TransportFactory } from './TransportFactory';
import { BlobChunkReader, createSha3Hasher } from './upload/Hasher';
import { RetryPolicy, timeoutSleeper } from './upload/RetryPolicy';
import { UploadManager } from './upload/UploadManager';
import { UploadQueue } from './upload/UploadQueue';

export interface ApiServices {
  readonly session: SessionManager;
  readonly folders: FolderApi;
  readonly files: FileApi;
  readonly uploads: UploadQueue;
  readonly saver: FileSaver;
}

export interface ApiEnvironment {
  readonly baseUrl: string;
  readonly refreshStore: RefreshTokenStore;
  readonly document: Document;
  readonly createId: () => string;
}

const UPLOAD_MAX_ATTEMPTS = 4;
const UPLOAD_BASE_DELAY_MS = 500;

interface Core {
  readonly tokens: TokenStore;
  readonly transports: TransportFactory;
  readonly guard: ApiCallGuard;
  readonly publicAuth: AuthApiClient;
  readonly refresher: TokenRefresher;
}

export class ApiServicesFactory {
  constructor(private readonly environment: ApiEnvironment) {}

  create(): ApiServices {
    return this.assemble(this.createCore());
  }

  private createCore(): Core {
    const tokens = new TokenStore(this.environment.refreshStore);
    const transports = new TransportFactory(this.environment.baseUrl);
    const guard = new ApiCallGuard(new ConnectErrorTranslator());
    const publicAuth = new AuthApiClient(createClient(AuthService, transports.createPublic()), guard, new AuthSessionMapper());
    return { tokens, transports, guard, publicAuth, refresher: new TokenRefresher(publicAuth, tokens) };
  }

  private assemble(core: Core): ApiServices {
    const interceptor = new AuthInterceptor(core.tokens, core.refresher);
    const secured = core.transports.createSecured(interceptor.interceptor);
    const securedAuth = new AuthApiClient(createClient(AuthService, secured), core.guard, new AuthSessionMapper());
    const session = new SessionManager(core.publicAuth, securedAuth, core.tokens, core.refresher);
    return { session, ...this.createResources(secured, core.guard) };
  }
  private createResources(secured: ReturnType<TransportFactory['createSecured']>, guard: ApiCallGuard) {
    const fileMapper = new FileItemMapper();
    const folderMapper = new FolderMapper();
    const folders = new FolderApiClient(createClient(FolderService, secured), guard, folderMapper, new FolderContentsMapper(folderMapper, fileMapper));
    const files = new FileApiClient(createClient(FileService, secured), guard, fileMapper);
    return { folders, files, uploads: this.createUploads(files), saver: this.createSaver() };
  }

  private createUploads(files: FileApi): UploadQueue {
    const retry = new RetryPolicy(UPLOAD_MAX_ATTEMPTS, UPLOAD_BASE_DELAY_MS, timeoutSleeper);
    const manager = new UploadManager(files, retry, new BlobChunkReader(), createSha3Hasher);
    return new UploadQueue(manager, this.environment.createId);
  }

  private createSaver(): FileSaver {
    return new BrowserFileSaver(this.environment.document, URL);
  }
}
