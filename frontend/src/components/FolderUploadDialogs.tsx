import type { ConflictMode } from '../api/upload/folderUploadTypes';
import type { PendingReview } from '../hooks/useUploadReview';
import { UploadConflictDialog } from './UploadConflictDialog';
import { UploadPrecheckDialog } from './UploadPrecheckDialog';

export interface FolderUploadDialogsProps {
  readonly pending: PendingReview | null;
  readonly onConfirmPrecheck: () => void;
  readonly onChooseMode: (mode: ConflictMode) => void;
  readonly onCancel: () => void;
}

export function FolderUploadDialogs({ pending, onConfirmPrecheck, onChooseMode, onCancel }: FolderUploadDialogsProps) {
  const views = {
    precheck: pending && <UploadPrecheckDialog plan={pending.review.plan} onContinue={onConfirmPrecheck} onCancel={onCancel} />,
    conflict: pending && <UploadConflictDialog names={pending.review.plan.conflicts} onChoose={onChooseMode} onCancel={onCancel} />,
  };
  return <>{pending === null ? null : views[pending.stage]}</>;
}
