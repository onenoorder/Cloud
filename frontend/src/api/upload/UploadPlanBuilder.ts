import { ItemNameValidator } from './ItemNameValidator';
import { pathKey, startsWithPath } from './folderUploadTypes';
import type { FolderPath, FolderTree, PlanIssue, TreeFile, UploadPlan } from './folderUploadTypes';

export const MAX_PATH_SEGMENTS = 32;

const HIDDEN_SYSTEM_FILES = new Set(['.ds_store', 'thumbs.db', 'desktop.ini']);

export interface PlanContext {
  readonly existingFolderNames: readonly string[];
  readonly remainingBytes: number | null;
}

interface CheckedTree {
  readonly dirs: readonly FolderPath[];
  readonly files: readonly TreeFile[];
  readonly invalid: readonly PlanIssue[];
}

const isUnder = (path: FolderPath, roots: readonly FolderPath[]): boolean => roots.some((root) => startsWithPath(path, root));

class TreeNameChecker {
  constructor(private readonly validator: ItemNameValidator) {}

  check(tree: FolderTree): CheckedTree {
    const bad = tree.dirs.filter((dir) => this.violationOf(dir) !== null);
    const dirs = tree.dirs.filter((dir) => !isUnder(dir, bad));
    const reachable = tree.files.filter((entry) => !isUnder(entry.dir, bad));
    return this.withFileNames({ dirs, files: reachable, invalid: this.dirIssues(bad) });
  }

  private withFileNames(tree: CheckedTree): CheckedTree {
    const badFiles = tree.files.filter((entry) => !this.validator.isValid(entry.file.name));
    const invalid = [...tree.invalid, ...badFiles.map((entry) => this.fileIssue(entry))];
    return { ...tree, files: tree.files.filter((entry) => !badFiles.includes(entry)), invalid };
  }

  private violationOf(dir: FolderPath): string | null {
    const last = dir[dir.length - 1] ?? '';
    return dir.length > MAX_PATH_SEGMENTS ? 'The folder is nested too deeply.' : this.validator.firstViolation(last);
  }

  private dirIssues(bad: readonly FolderPath[]): readonly PlanIssue[] {
    const roots = bad.filter((dir) => !bad.some((other) => other !== dir && startsWithPath(dir, other)));
    return roots.map((dir) => ({ path: pathKey(dir), reason: this.violationOf(dir) ?? '' }));
  }

  private fileIssue(entry: TreeFile): PlanIssue {
    return { path: pathKey([...entry.dir, entry.file.name]), reason: this.validator.firstViolation(entry.file.name) ?? '' };
  }
}

export class UploadPlanBuilder {
  private readonly checker: TreeNameChecker;

  constructor(validator: ItemNameValidator = new ItemNameValidator()) {
    this.checker = new TreeNameChecker(validator);
  }

  build(tree: FolderTree, context: PlanContext): UploadPlan {
    const visible = tree.files.filter((entry) => !this.isHidden(entry));
    const checked = this.checker.check({ dirs: tree.dirs, files: visible });
    return this.assemble(checked, tree.files.length - visible.length, context);
  }

  private assemble(checked: CheckedTree, hiddenSkipped: number, context: PlanContext): UploadPlan {
    const totalBytes = checked.files.reduce((sum, entry) => sum + entry.file.size, 0);
    const quotaExceeded = context.remainingBytes !== null && totalBytes > context.remainingBytes;
    return { ...checked, hiddenSkipped, totalBytes, quotaExceeded, conflicts: this.conflictsOf(checked.dirs, context) };
  }

  private conflictsOf(dirs: readonly FolderPath[], context: PlanContext): readonly string[] {
    const existing = new Set(context.existingFolderNames.map((name) => name.toLowerCase()));
    return dirs.filter((dir) => dir.length === 1 && existing.has(dir[0]?.toLowerCase() ?? '')).map((dir) => dir[0] ?? '');
  }

  private isHidden(entry: TreeFile): boolean {
    return HIDDEN_SYSTEM_FILES.has(entry.file.name.toLowerCase());
  }
}
