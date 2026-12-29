export class SingleFlight<T> {
  private pending: Promise<T> | null = null;

  run(operation: () => Promise<T>): Promise<T> {
    this.pending = this.pending ?? this.start(operation);
    return this.pending;
  }

  private start(operation: () => Promise<T>): Promise<T> {
    return operation().finally(() => {
      this.pending = null;
    });
  }
}
