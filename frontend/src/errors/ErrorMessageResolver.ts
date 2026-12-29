import { EpicCloudError } from './EpicCloudError';

const GENERIC_MESSAGE = 'Something went wrong.';

export const errorMessageOf = (error: unknown): string => (error instanceof EpicCloudError ? error.message : GENERIC_MESSAGE);
