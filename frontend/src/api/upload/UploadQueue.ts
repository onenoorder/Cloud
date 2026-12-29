import { Subject } from '../Subject';
import type { Unsubscribe } from '../Subject';
import type { UploadProgress, UploadRequest, UploadService } from './uploadTypes';

const FINISHED = new Set(['done', 'failed', 'cancelled']);

export class UploadQueue {
  private items: readonly UploadProgress[] = [];
  private tail: Promise<unknown> = Promise.resolve();
  private readonly controllers = new Map<string, AbortController>();
  private readonly changes = new Subject<void>();
  private readonly completions = new Subject<UploadProgress>();

  constructor(
    private readonly service: UploadService,
    private readonly createId: () => string,
  ) {
    this.service.subscribe((progress) => this.apply(progress));
  }

  readonly subscribe = (listener: () => void): Unsubscribe => this.changes.subscribe(listener);

  readonly snapshot = (): readonly UploadProgress[] => this.items;

  onCompleted(listener: (item: UploadProgress) => void): Unsubscribe {
    return this.completions.subscribe(listener);
  }

  enqueue(files: readonly File[], folderId: string): void {
    files.forEach((file) => this.add({ id: this.createId(), file, folderId }));
  }

  cancel(id: string): void {
    this.controllers.get(id)?.abort();
    this.replace(id, (item) => ({ ...item, status: 'cancelled' }));
  }

  clearFinished(): void {
    this.publish(this.items.filter((item) => !FINISHED.has(item.status)));
  }

  private add(request: UploadRequest): void {
    this.controllers.set(request.id, new AbortController());
    this.publish([...this.items, this.queuedItem(request)]);
    this.tail = this.tail.then(() => this.run(request));
  }

  private queuedItem(request: UploadRequest): UploadProgress {
    const { id, file, folderId } = request;
    return { id, folderId, fileName: file.name, loadedBytes: 0, totalBytes: file.size, status: 'queued', message: null };
  }

  private async run(request: UploadRequest): Promise<void> {
    const controller = this.controllers.get(request.id);
    await this.service.upload(request, controller?.signal).catch(() => undefined);
    this.controllers.delete(request.id);
  }

  private apply(progress: UploadProgress): void {
    this.replace(progress.id, (current) => (current.status === 'cancelled' ? current : progress));
    this.notifyWhenDone(progress);
  }

  private notifyWhenDone(progress: UploadProgress): void {
    if (progress.status === 'done') {
      this.completions.notify(progress);
    }
  }

  private replace(id: string, update: (item: UploadProgress) => UploadProgress): void {
    this.publish(this.items.map((item) => (item.id === id ? update(item) : item)));
  }

  private publish(items: readonly UploadProgress[]): void {
    this.items = items;
    this.changes.notify();
  }
}
