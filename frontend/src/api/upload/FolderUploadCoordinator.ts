import { StorageNotApprovedError } from '../../errors/EpicCloudError';
import { errorMessageOf } from '../../errors/ErrorMessageResolver';
import type { FolderApi } from '../contracts';
import { Subject } from '../Subject';
import type { Unsubscribe } from '../Subject';
import { ExistingNameLookup } from './ExistingNameLookup';
import { FolderPathEnsurer } from './FolderPathEnsurer';
import { pathKey } from './folderUploadTypes';
import type { ConflictMode, FolderPath, FolderTree, FolderUploadState, PlanReview, TreeFile, UploadPlan } from './folderUploadTypes';
import { FolderUploadStateComposer, IDLE_RUN } from './FolderUploadStateComposer';
import type { RunData } from './FolderUploadStateComposer';
import { TopLevelRenamer } from './TopLevelRenamer';
import { UploadPlanBuilder } from './UploadPlanBuilder';
import type { UploadQueue } from './UploadQueue';

export interface QuotaSource {
  remainingBytes(): Promise<number | null>;
}

export class UnknownQuotaSource implements QuotaSource {
  remainingBytes(): Promise<number | null> {
    return Promise.resolve(null);
  }
}

interface RunContext {
  readonly rootId: string;
  readonly ensurer: FolderPathEnsurer;
  readonly lookup: ExistingNameLookup;
  readonly conflicts: ReadonlySet<string>;
  readonly dirErrors: Map<string, string>;
}

type FolderGateway = Pick<FolderApi, 'list' | 'ensurePath'>;

const lower = (name: string): string => name.toLowerCase();

const byDepth = (a: FolderPath, b: FolderPath): number => a.length - b.length;

const distinctDirs = (entries: readonly TreeFile[]): readonly FolderPath[] => [...new Map(entries.map((entry) => [pathKey(entry.dir), entry.dir])).values()];

export class FolderUploadCoordinator {
  private run: RunData = IDLE_RUN;
  private halted = false;
  private context: RunContext | undefined;
  private current: FolderUploadState;
  private readonly changes = new Subject<void>();
  private readonly composer = new FolderUploadStateComposer();
  private readonly builder = new UploadPlanBuilder();
  private readonly renamer = new TopLevelRenamer();

  constructor(
    private readonly folders: FolderGateway,
    private readonly queue: UploadQueue,
    private readonly quota: QuotaSource,
  ) {
    this.current = this.composer.compose([], IDLE_RUN);
    this.queue.subscribe(() => this.refresh());
    this.queue.onFailed(({ error }) => this.stopWhenUnapproved(error));
  }

  readonly subscribe = (listener: () => void): Unsubscribe => this.changes.subscribe(listener);

  readonly snapshot = (): FolderUploadState => this.current;

  async plan(tree: FolderTree, targetFolderId: string): Promise<PlanReview> {
    const contents = await this.folders.list(targetFolderId);
    const folderNames = contents.folders.map((folder) => folder.name);
    const remainingBytes = await this.quota.remainingBytes();
    const plan = this.builder.build(tree, { existingFolderNames: folderNames, remainingBytes });
    return { plan, targetFolderId, takenNames: [...folderNames, ...contents.files.map((file) => file.name)] };
  }

  async start(review: PlanReview, mode: ConflictMode): Promise<void> {
    const plan = mode === 'keepBoth' ? this.renamer.apply(review.plan, review.takenNames) : review.plan;
    this.begin(plan);
    this.context = this.newContext(review.targetFolderId, plan);
    await this.prepare(plan.files, plan.dirs, this.context);
  }

  async retry(): Promise<void> {
    const again = this.run.prepFailed.map((failure) => failure.entry);
    this.update({ prepFailed: [] });
    this.queue.retryFailed();
    await this.retryPrepared(again);
  }

  cancel(): void {
    this.halted = true;
    this.queue.cancelAll();
    this.update({ stopMessage: null });
  }

  dismiss(): void {
    this.queue.clearFinished();
    this.run = IDLE_RUN;
    this.refresh();
  }

  private newContext(rootId: string, plan: UploadPlan): RunContext {
    const conflicts = new Set(plan.conflicts.map(lower));
    return { rootId, conflicts, ensurer: new FolderPathEnsurer(this.folders), lookup: new ExistingNameLookup(this.folders), dirErrors: new Map() };
  }

  private begin(plan: UploadPlan): void {
    this.resetWhenIdle();
    this.halted = false;
    this.update({ started: true, skipped: [...this.run.skipped, ...this.skippedFrom(plan)] });
  }

  private resetWhenIdle(): void {
    if (!this.isActive()) {
      this.queue.clearFinished();
      this.run = IDLE_RUN;
    }
  }

  private isActive(): boolean {
    return this.current.status === 'preparing' || this.current.status === 'uploading';
  }

  private skippedFrom(plan: UploadPlan): readonly string[] {
    const invalid = plan.invalid.map((issue) => `${issue.path}: ${issue.reason}`);
    return plan.hiddenSkipped > 0 ? [...invalid, `${plan.hiddenSkipped} hidden system file(s)`] : invalid;
  }

  private async retryPrepared(again: readonly TreeFile[]): Promise<void> {
    this.halted = false;
    this.context?.dirErrors.clear();
    await this.prepareWithContext(again);
  }

  private async prepareWithContext(again: readonly TreeFile[]): Promise<void> {
    if (this.context !== undefined) {
      await this.prepare(again, distinctDirs(again), this.context);
    }
  }

  private async prepare(files: readonly TreeFile[], dirs: readonly FolderPath[], context: RunContext): Promise<void> {
    this.update({ preparing: true });
    await this.ensureDirs(dirs, context);
    await Promise.all(files.map((entry) => this.dispatch(entry, context)));
    this.update({ preparing: false });
  }

  private async ensureDirs(dirs: readonly FolderPath[], context: RunContext): Promise<void> {
    const ordered = [...dirs].sort(byDepth);
    await ordered.reduce((chain, dir) => chain.then(() => this.ensureOne(dir, context)), Promise.resolve());
  }

  private async ensureOne(dir: FolderPath, context: RunContext): Promise<void> {
    if (!this.halted) {
      await context.ensurer.ensure(context.rootId, dir).catch((error: unknown) => this.dirFailed(dir, error, context));
    }
  }

  private dirFailed(dir: FolderPath, error: unknown, context: RunContext): void {
    context.dirErrors.set(pathKey(dir), errorMessageOf(error));
    this.stopWhenUnapproved(error);
  }

  private async dispatch(entry: TreeFile, context: RunContext): Promise<void> {
    const failure = context.dirErrors.get(pathKey(entry.dir));
    await (failure === undefined ? this.enqueueOrSkip(entry, context) : this.recordFailure(entry, failure));
  }

  private async enqueueOrSkip(entry: TreeFile, context: RunContext): Promise<void> {
    if (!this.halted) {
      await this.place(entry, context).catch((error: unknown) => this.recordFailure(entry, errorMessageOf(error)));
    }
  }

  private async place(entry: TreeFile, context: RunContext): Promise<void> {
    const folderId = await context.ensurer.ensure(context.rootId, entry.dir);
    const exists = this.needsCheck(entry, context) && (await context.lookup.hasFile(folderId, entry.file.name));
    this.queueOrSkip(entry, folderId, exists);
  }

  private needsCheck(entry: TreeFile, context: RunContext): boolean {
    return entry.dir.length === 0 || context.conflicts.has(lower(entry.dir[0] ?? ''));
  }

  private queueOrSkip(entry: TreeFile, folderId: string, exists: boolean): void {
    if (exists) {
      this.update({ skipped: [...this.run.skipped, `${pathKey([...entry.dir, entry.file.name])} (already exists)`] });
    } else {
      this.queue.enqueue([entry.file], folderId);
    }
  }

  private recordFailure(entry: TreeFile, message: string): void {
    this.update({ prepFailed: [...this.run.prepFailed, { entry, message }] });
  }

  private stopWhenUnapproved(error: unknown): void {
    if (error instanceof StorageNotApprovedError) {
      this.halted = true;
      this.queue.cancelAll();
      this.update({ stopMessage: error.message });
    }
  }

  private update(patch: Partial<RunData>): void {
    this.run = { ...this.run, ...patch };
    this.refresh();
  }

  private refresh(): void {
    this.current = this.composer.compose(this.queue.snapshot(), this.run);
    this.changes.notify();
  }
}
