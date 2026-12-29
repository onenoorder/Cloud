import { QueryClient } from '@tanstack/react-query';
import { NetworkError } from '../errors/EpicCloudError';

const MAX_NETWORK_RETRIES = 2;

const shouldRetry = (failureCount: number, error: unknown): boolean => error instanceof NetworkError && failureCount < MAX_NETWORK_RETRIES;

export const createQueryClient = (): QueryClient =>
  new QueryClient({ defaultOptions: { queries: { retry: shouldRetry, refetchOnWindowFocus: false } } });
