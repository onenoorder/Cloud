import { createClient } from '@connectrpc/connect';
import { AdminService } from '../gen/admin_pb';
import { AuthService } from '../gen/auth_pb';
import { FileService } from '../gen/files_pb';
import { FolderService } from '../gen/folders_pb';
import { ConnectErrorTranslator } from '../errors/ConnectErrorTranslator';
import { ApiCallGuard } from './ApiCallGuard';
import { AdminApiClient } from './AdminApiClient';
import { AuthApiClient } from './AuthApiClient';
import { AuthInterceptor } from './AuthInterceptor';
import { BrowserFileSaver } from './BrowserFileSaver';
import type { AdminApi, FileApi, FileSaver, FolderApi } from './contracts';
import { FileApiClient } from './FileApiClient';
import { FolderApiClient } from './FolderApiClient';
import { AuthSessionMapper, FileItemMapper, FolderContentsMapper, FolderMapper, UserSummaryMapper } from './mappers';
import { SessionManager } from './SessionManager';
import { TokenRefresher } from './TokenRefresher';
import { TokenStore } from './TokenStore';
import type { RefreshTokenStore } from './TokenStore';
import { TransportFactory } from './TransportFactory';
import { ConcurrencyLimiter } from './upload/ConcurrencyLimiter';
import { FolderUploadCoordinator, UnknownQuotaSource } from './upload/FolderUploadCoordinator';
import { BlobChunkReader, createSha3Hasher } from './upload/Hasher';
import { RetryPolicy, timeoutSleeper } from './upload/RetryPolicy';
import { UploadManager } from './upload/UploadManager';
import { UploadQueue } from './upload/UploadQueue';

export interface ApiServices {
  readonly session: SessionManager;
  readonly admin: AdminApi;
  readonly folders: FolderApi;
  readonly files: FileApi;
  readonly uploads: UploadQueue;
  readonly folderUploads: FolderUploadCoordinator;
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
const FOLDER_UPLOAD_PARALLELISM = 3;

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
    const clients = this.createFileClients(secured, guard);
    const admin = new AdminApiClient(createClient(AdminService, secured), guard, new UserSummaryMapper());
    return { admin, ...clients, ...this.createUploads(clients.folders, clients.files), saver: this.createSaver() };
  }

  private createFileClients(secured: ReturnType<TransportFactory['createSecured']>, guard: ApiCallGuard) {
    const fileMapper = new FileItemMapper();
    const folderMapper = new FolderMapper();
    const folders = new FolderApiClient(createClient(FolderService, secured), guard, folderMapper, new FolderContentsMapper(folderMapper, fileMapper));
    const files = new FileApiClient(createClient(FileService, secured), guard, fileMapper);
    return { folders, files };
  }

  private createUploads(folders: FolderApi, files: FileApi) {
    const folderQueue = this.createQueue(files, FOLDER_UPLOAD_PARALLELISM);
    const folderUploads = new FolderUploadCoordinator(folders, folderQueue, new UnknownQuotaSource());
    return { uploads: this.createQueue(files, 1), folderUploads };
  }

  private createQueue(files: FileApi, parallelism: number): UploadQueue {
    const retry = new RetryPolicy(UPLOAD_MAX_ATTEMPTS, UPLOAD_BASE_DELAY_MS, timeoutSleeper);
    const manager = new UploadManager(files, retry, new BlobChunkReader(), createSha3Hasher);
    return new UploadQueue(manager, this.environment.createId, new ConcurrencyLimiter(parallelism));
  }

  private createSaver(): FileSaver {
    return new BrowserFileSaver(this.environment.document, URL);
  }
}
