import { Code, ConnectError } from '@connectrpc/connect';
import { ConnectErrorTranslator } from './ConnectErrorTranslator';
import {
  CancelledError,
  ConflictError,
  EpicCloudError,
  NetworkError,
  NotFoundError,
  PermissionDeniedError,
  QuotaExceededError,
  RateLimitError,
  UnauthorizedError,
  UnknownApiError,
  ValidationError,
} from './EpicCloudError';
import { errorMessageOf } from './ErrorMessageResolver';

describe('ConnectErrorTranslator', () => {
  it.each([
    [Code.NotFound, NotFoundError],
    [Code.InvalidArgument, ValidationError],
    [Code.FailedPrecondition, ValidationError],
    [Code.Unauthenticated, UnauthorizedError],
    [Code.PermissionDenied, PermissionDeniedError],
    [Code.AlreadyExists, ConflictError],
    [Code.Unavailable, NetworkError],
    [Code.DeadlineExceeded, NetworkError],
    [Code.Canceled, CancelledError],
    [Code.Internal, UnknownApiError],
  ])('maps connect code %s to the matching wrapper when translating', (code, expected) => {
    // Arrange
    const sut = new ConnectErrorTranslator();

    // Act
    const result = sut.translate(new ConnectError('boom', code));

    // Assert
    expect(result).toBeInstanceOf(expected);
  });

  it('keeps the server message when translating an InvalidArgument error', () => {
    // Arrange
    const sut = new ConnectErrorTranslator();

    // Act
    const result = sut.translate(new ConnectError('The current password is incorrect.', Code.InvalidArgument));

    // Assert
    expect(result.message).toBe('The current password is incorrect.');
  });

  it('maps ResourceExhausted to RateLimitError when the message mentions too many attempts', () => {
    // Arrange
    const sut = new ConnectErrorTranslator();

    // Act
    const result = sut.translate(new ConnectError('Too many login attempts', Code.ResourceExhausted));

    // Assert
    expect(result).toBeInstanceOf(RateLimitError);
  });

  it('maps ResourceExhausted to QuotaExceededError when the message is about storage', () => {
    // Arrange
    const sut = new ConnectErrorTranslator();

    // Act
    const result = sut.translate(new ConnectError('storage full', Code.ResourceExhausted));

    // Assert
    expect(result).toBeInstanceOf(QuotaExceededError);
  });

  it('maps a fetch TypeError to NetworkError when the network fails', () => {
    // Arrange
    const sut = new ConnectErrorTranslator();

    // Act
    const result = sut.translate(new TypeError('Failed to fetch'));

    // Assert
    expect(result).toBeInstanceOf(NetworkError);
  });

  it('keeps the original error as cause when translating', () => {
    // Arrange
    const sut = new ConnectErrorTranslator();
    const original = new ConnectError('missing', Code.NotFound);

    // Act
    const result = sut.translate(original);

    // Assert
    expect(result.cause).toBe(original);
  });

  it('returns the same instance when the error is already an EpicCloudError', () => {
    // Arrange
    const sut = new ConnectErrorTranslator();
    const original = new ConflictError('exists');

    // Act
    const result = sut.translate(original);

    // Assert
    expect(result).toBe(original);
  });
});

describe('EpicCloudError', () => {
  it('uses the subclass name when created', () => {
    // Arrange

    // Act
    const error = new NotFoundError('x');

    // Assert
    expect(error.name).toBe('NotFoundError');
  });
});

describe('errorMessageOf', () => {
  it('returns the wrapper message when the error is an EpicCloudError', () => {
    // Arrange
    const error = new EpicCloudError('Readable');

    // Act
    const message = errorMessageOf(error);

    // Assert
    expect(message).toBe('Readable');
  });

  it('returns a generic message when the error is not an EpicCloudError', () => {
    // Arrange
    const error = new Error('secret internals');

    // Act
    const message = errorMessageOf(error);

    // Assert
    expect(message).toBe('Something went wrong.');
  });
});
