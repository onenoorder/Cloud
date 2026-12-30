import { useCallback, useMemo, useState } from 'react';
import type { ConflictMode, FolderTree, PlanReview } from '../api/upload/folderUploadTypes';
import type { FolderUploadCoordinator } from '../api/upload/FolderUploadCoordinator';
import { useNotifier } from '../state/NotificationContext';
import { ReviewStages } from './ReviewStages';
import type { ReviewStage } from './ReviewStages';

export interface PendingReview {
  readonly review: PlanReview;
  readonly stage: ReviewStage;
}

type SetPending = (pending: PendingReview | null) => void;

interface ReviewRunner {
  start(review: PlanReview, mode: ConflictMode): void;
  advance(review: PlanReview, stage: ReviewStage | null): void;
}

const stages = new ReviewStages();

const withPending = (pending: PendingReview | null, action: (value: PendingReview) => void): void => {
  if (pending !== null) {
    action(pending);
  }
};

const runReview = (coordinator: FolderUploadCoordinator, setPending: SetPending, review: PlanReview, mode: ConflictMode): void => {
  setPending(null);
  void coordinator.start(review, mode);
};

const planTree = (coordinator: FolderUploadCoordinator, folderId: string | undefined, tree: FolderTree, open: (review: PlanReview) => void, onError: (error: unknown) => void): void => {
  if (folderId !== undefined) {
    void coordinator.plan(tree, folderId).then(open).catch(onError);
  }
};

function useReviewRunner(coordinator: FolderUploadCoordinator, setPending: SetPending): ReviewRunner {
  const start = useCallback((review: PlanReview, mode: ConflictMode) => runReview(coordinator, setPending, review, mode), [coordinator, setPending]);
  const advance = useCallback((review: PlanReview, stage: ReviewStage | null) => (stage === null ? start(review, 'merge') : setPending({ review, stage })), [start, setPending]);
  return useMemo(() => ({ start, advance }), [start, advance]);
}

function useTreePlanner(coordinator: FolderUploadCoordinator, folderId: string | undefined, runner: ReviewRunner) {
  const { notifyError } = useNotifier();
  const open = useCallback((review: PlanReview) => runner.advance(review, stages.first(review.plan)), [runner]);
  return useCallback((tree: FolderTree) => planTree(coordinator, folderId, tree, open, notifyError), [coordinator, folderId, open, notifyError]);
}

function useReviewChoices(pending: PendingReview | null, runner: ReviewRunner, setPending: SetPending) {
  const confirmPrecheck = () => withPending(pending, (p) => runner.advance(p.review, stages.afterPrecheck(p.review.plan)));
  const chooseMode = (mode: ConflictMode) => withPending(pending, (p) => runner.start(p.review, mode));
  return { confirmPrecheck, chooseMode, cancelReview: () => setPending(null) };
}

export function useUploadReview(coordinator: FolderUploadCoordinator, folderId: string | undefined) {
  const [pending, setPending] = useState<PendingReview | null>(null);
  const runner = useReviewRunner(coordinator, setPending);
  const addTree = useTreePlanner(coordinator, folderId, runner);
  return { pending, addTree, ...useReviewChoices(pending, runner, setPending) };
}
