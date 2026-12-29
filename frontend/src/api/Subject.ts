export type Listener<T> = (value: T) => void;
export type Unsubscribe = () => void;

export class Subject<T> {
  private readonly listeners = new Set<Listener<T>>();

  readonly subscribe = (listener: Listener<T>): Unsubscribe => {
    this.listeners.add(listener);
    return () => this.listeners.delete(listener);
  };

  notify(value: T): void {
    this.listeners.forEach((listener) => listener(value));
  }
}
