export class ConcurrencyLimiter {
  private active = 0;
  private readonly waiting: (() => void)[] = [];

  constructor(private readonly limit: number) {}

  async run<T>(task: () => Promise<T>): Promise<T> {
    await this.acquire();
    return task().finally(() => this.release());
  }

  private acquire(): Promise<void> {
    const mustWait = this.active >= this.limit;
    return mustWait ? new Promise((resolve) => this.waiting.push(resolve)) : this.take();
  }

  private take(): Promise<void> {
    this.active += 1;
    return Promise.resolve();
  }

  private release(): void {
    const next = this.waiting.shift();
    return next === undefined ? this.free() : next();
  }

  private free(): void {
    this.active -= 1;
  }
}
