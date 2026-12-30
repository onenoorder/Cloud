import { Code, ConnectError } from '@connectrpc/connect';
import {
  AdminPasswordChangeRequiredError,
  CancelledError,
  ConflictError,
  EpicCloudError,
  NetworkError,
  NotFoundError,
  PermissionDeniedError,
  QuotaExceededError,
  RateLimitError,
  StorageNotApprovedError,
  UnauthorizedError,
  UnknownApiError,
  ValidationError,
} from './EpicCloudError';

type ErrorFactory = (cause: ConnectError) => EpicCloudError;

const RATE_LIMIT_HINT = /too many|rate/i;

export const ERROR_CODE_TRAILER = 'error-code';

const permissionReasons: ReadonlyMap<string, ErrorFactory> = new Map<string, ErrorFactory>([
  ['STORAGE_NOT_APPROVED', (c) => new StorageNotApprovedError('Waiting for approval by the administrator.', { cause: c })],
  ['ADMIN_PASSWORD_CHANGE_REQUIRED', (c) => new AdminPasswordChangeRequiredError('Change the administrator password first.', { cause: c })],
]);

export class ConnectErrorTranslator {
  private readonly factories: ReadonlyMap<Code, ErrorFactory> = new Map<Code, ErrorFactory>([
    [Code.NotFound, (c) => new NotFoundError('The item was not found.', { cause: c })],
    [Code.InvalidArgument, (c) => new ValidationError(c.rawMessage || 'The request is not valid.', { cause: c })],
    [Code.FailedPrecondition, (c) => new ValidationError('The request is not valid.', { cause: c })],
    [Code.Unauthenticated, (c) => new UnauthorizedError('Please sign in again.', { cause: c })],
    [Code.PermissionDenied, (c) => this.denied(c)],
    [Code.AlreadyExists, (c) => new ConflictError('An item with that name already exists.', { cause: c })],
    [Code.ResourceExhausted, (c) => this.exhausted(c)],
    [Code.Unavailable, (c) => new NetworkError('The server cannot be reached.', { cause: c })],
    [Code.DeadlineExceeded, (c) => new NetworkError('The server took too long to respond.', { cause: c })],
    [Code.Canceled, (c) => new CancelledError('The operation was cancelled.', { cause: c })],
  ]);

  private readonly networkFactory: ErrorFactory = (c) => new NetworkError('The server cannot be reached.', { cause: c });

  private readonly unknownFactory: ErrorFactory = (c) => new UnknownApiError('Something went wrong.', { cause: c });

  translate(error: unknown): EpicCloudError {
    const connectError = ConnectError.from(error);
    const factory = this.factoryFor(error, connectError);
    return error instanceof EpicCloudError ? error : factory(connectError);
  }

  private factoryFor(original: unknown, error: ConnectError): ErrorFactory {
    return original instanceof TypeError ? this.networkFactory : (this.factories.get(error.code) ?? this.unknownFactory);
  }

  private denied(cause: ConnectError): EpicCloudError {
    const reason = permissionReasons.get(cause.metadata.get(ERROR_CODE_TRAILER) ?? '');
    return reason === undefined ? new PermissionDeniedError('You are not allowed to do that.', { cause }) : reason(cause);
  }

  private exhausted(cause: ConnectError): EpicCloudError {
    const isRateLimit = RATE_LIMIT_HINT.test(cause.rawMessage);
    return isRateLimit
      ? new RateLimitError('Too many attempts. Try again later.', { cause })
      : new QuotaExceededError('Your storage quota is exhausted.', { cause });
  }
}
