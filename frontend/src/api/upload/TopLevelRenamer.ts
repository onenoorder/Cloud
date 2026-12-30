import type { FolderPath, UploadPlan } from './folderUploadTypes';

const lower = (name: string): string => name.toLowerCase();

export class TopLevelRenamer {
  apply(plan: UploadPlan, takenNames: readonly string[]): UploadPlan {
    const renames = this.renamesFor(plan, takenNames);
    const files = plan.files.map((entry) => ({ ...entry, dir: this.rename(entry.dir, renames) }));
    return { ...plan, dirs: plan.dirs.map((dir) => this.rename(dir, renames)), files, conflicts: [] };
  }

  private renamesFor(plan: UploadPlan, takenNames: readonly string[]): ReadonlyMap<string, string> {
    const tops = plan.dirs.filter((dir) => dir.length === 1).map((dir) => dir[0] ?? '');
    const used = new Set([...takenNames, ...tops].map(lower));
    return new Map(plan.conflicts.map((name) => [lower(name), this.claimFree(name, used)]));
  }

  private claimFree(name: string, used: Set<string>): string {
    const candidate = this.firstFree(name, used, 1);
    used.add(lower(candidate));
    return candidate;
  }

  private firstFree(name: string, used: ReadonlySet<string>, attempt: number): string {
    const candidate = `${name} (${attempt})`;
    return used.has(lower(candidate)) ? this.firstFree(name, used, attempt + 1) : candidate;
  }

  private rename(path: FolderPath, renames: ReadonlyMap<string, string>): FolderPath {
    const renamed = renames.get(lower(path[0] ?? ''));
    return renamed === undefined ? path : [renamed, ...path.slice(1)];
  }
}
