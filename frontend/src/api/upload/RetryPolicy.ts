import { NetworkError } from '../../errors/EpicCloudError';

export type Sleeper = (milliseconds: number) => Promise<void>;

export const timeoutSleeper: Sleeper = (milliseconds) => new Promise((resolve) => setTimeout(resolve, milliseconds));

export class RetryPolicy {
  constructor(
    private readonly maxAttempts: number,
    private readonly baseDelayMs: number,
    private readonly sleep: Sleeper,
  ) {}

  async execute<T>(operation: () => Promise<T>, attempt = 1): Promise<T> {
    let result: T;
    try {
      result = await operation();
    } catch (error) {
      result = await this.handleFailure(operation, error, attempt);
    }
    return result;
  }

  private handleFailure<T>(operation: () => Promise<T>, error: unknown, attempt: number): Promise<T> {
    return this.shouldRetry(error, attempt) ? this.retryAfterDelay(operation, attempt) : this.fail(error);
  }

  private shouldRetry(error: unknown, attempt: number): boolean {
    return error instanceof NetworkError && attempt < this.maxAttempts;
  }

  private async retryAfterDelay<T>(operation: () => Promise<T>, attempt: number): Promise<T> {
    await this.sleep(this.baseDelayMs * 2 ** (attempt - 1));
    return this.execute(operation, attempt + 1);
  }

  private async fail(error: unknown): Promise<never> {
    throw error;
  }
}
