import { QueryClient } from '@tanstack/react-query';
import { NetworkError, NotFoundError } from '../errors/EpicCloudError';
import { createQueryClient } from './createQueryClient';

const retryOf = (client: QueryClient) => client.getDefaultOptions().queries?.retry as (count: number, error: unknown) => boolean;

describe('createQueryClient', () => {
  it.each([
    ['a NetworkError on the first failure', 0, new NetworkError('x'), true],
    ['a NetworkError after two retries', 2, new NetworkError('x'), false],
    ['a NotFoundError', 0, new NotFoundError('x'), false],
  ])('decides the retry for %s when a query fails', (_label, count, error, expected) => {
    // Arrange
    const retry = retryOf(createQueryClient());

    // Act
    const shouldRetry = retry(count, error);

    // Assert
    expect(shouldRetry).toBe(expected);
  });
});
