import type { UploadPlan } from '../api/upload/folderUploadTypes';

export type ReviewStage = 'precheck' | 'conflict';

export class ReviewStages {
  first(plan: UploadPlan): ReviewStage | null {
    return this.needsPrecheck(plan) ? 'precheck' : this.afterPrecheck(plan);
  }

  afterPrecheck(plan: UploadPlan): ReviewStage | null {
    return plan.conflicts.length > 0 ? 'conflict' : null;
  }

  private needsPrecheck(plan: UploadPlan): boolean {
    return plan.invalid.length > 0 || plan.quotaExceeded;
  }
}
