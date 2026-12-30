export class EpicCloudError extends Error {
  constructor(message: string, options?: { readonly cause?: unknown }) {
    super(message, options);
    this.name = new.target.name;
  }
}

export class NotFoundError extends EpicCloudError {}
export class ValidationError extends EpicCloudError {}
export class UnauthorizedError extends EpicCloudError {}
export class PermissionDeniedError extends EpicCloudError {}
export class StorageNotApprovedError extends PermissionDeniedError {}
export class AdminPasswordChangeRequiredError extends PermissionDeniedError {}
export class ConflictError extends EpicCloudError {}
export class QuotaExceededError extends EpicCloudError {}
export class RateLimitError extends EpicCloudError {}
export class NetworkError extends EpicCloudError {}
export class CancelledError extends EpicCloudError {}
export class UnknownApiError extends EpicCloudError {}
export class MissingProviderError extends EpicCloudError {}
