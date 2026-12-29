import { MissingProviderError } from '../errors/EpicCloudError';

export function requireContext<T>(value: T | null, providerName: string): T {
  if (value === null) {
    throw new MissingProviderError(`${providerName} is missing.`);
  }
  return value;
}
