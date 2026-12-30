import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import type { FolderUploadState, UploadPlan } from '../api/upload/folderUploadTypes';
import { ReviewStages } from '../hooks/ReviewStages';
import { UploadPanel } from './UploadPanel';
import { UploadPrecheckDialog } from './UploadPrecheckDialog';
import { UploadStateFormatter } from './UploadStateFormatter';

const aState = (overrides: Partial<FolderUploadState> = {}): FolderUploadState => ({
  status: 'finished',
  totalFiles: 3,
  totalBytes: 2048,
  loadedBytes: 1024,
  uploaded: 1,
  cancelled: 0,
  skipped: [],
  failed: [],
  stopMessage: null,
  ...overrides,
});

const aPlan = (overrides: Partial<UploadPlan> = {}): UploadPlan => ({
  dirs: [],
  files: [],
  invalid: [],
  hiddenSkipped: 0,
  totalBytes: 0,
  quotaExceeded: false,
  conflicts: [],
  ...overrides,
});

const handlers = () => ({ onCancel: vi.fn(), onRetry: vi.fn(), onDismiss: vi.fn() });

describe('UploadPanel', () => {
  it('shows nothing when no upload is running', () => {
    // Arrange

    // Act
    const { container } = render(<UploadPanel state={aState({ status: 'idle' })} {...handlers()} />);

    // Assert
    expect(container).toBeEmptyDOMElement();
  });

  it('shows the overall progress in bytes and files when uploading', () => {
    // Arrange

    // Act
    render(<UploadPanel state={aState({ status: 'uploading' })} {...handlers()} />);

    // Assert
    expect(screen.getByRole('progressbar', { name: 'Overall upload progress' })).toHaveAttribute('aria-valuenow', '50');
    expect(screen.getByText('1.0 KB of 2.0 KB · 1 of 3 files')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Cancel upload' })).toBeInTheDocument();
  });

  it('limits the listed failures and offers retry when files failed', async () => {
    // Arrange
    const user = userEvent.setup();
    const actions = handlers();
    const failed = Array.from({ length: 7 }, (_, index) => ({ name: `f${index}`, message: 'no' }));
    render(<UploadPanel state={aState({ failed })} {...actions} />);

    // Act
    await user.click(screen.getByRole('button', { name: 'Retry failed' }));

    // Assert
    expect(actions.onRetry).toHaveBeenCalledTimes(1);
    expect(screen.getByText('and 2 more')).toBeInTheDocument();
  });

  it('shows the stop message and hides retry when the upload was stopped', () => {
    // Arrange
    const state = aState({ stopMessage: 'Waiting for approval.', failed: [{ name: 'a', message: 'x' }] });

    // Act
    render(<UploadPanel state={state} {...handlers()} />);

    // Assert
    expect(screen.getByText('Waiting for approval.')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Retry failed' })).not.toBeInTheDocument();
  });
});

describe('UploadPrecheckDialog', () => {
  it('disables continuing when the selection exceeds the quota', () => {
    // Arrange

    // Act
    render(<UploadPrecheckDialog plan={aPlan({ quotaExceeded: true })} onContinue={vi.fn()} onCancel={vi.fn()} />);

    // Assert
    expect(screen.getByRole('button', { name: 'Continue' })).toBeDisabled();
    expect(screen.getByText(/larger than your remaining storage/)).toBeInTheDocument();
  });
});

describe('UploadStateFormatter', () => {
  it.each([
    [0, 0, 0],
    [1024, 2048, 50],
  ])('computes the percentage for %s of %s bytes -> %s', (loaded, total, expected) => {
    // Arrange
    const sut = new UploadStateFormatter();

    // Act
    const percent = sut.percent(aState({ loadedBytes: loaded, totalBytes: total }));

    // Assert
    expect(percent).toBe(expected);
  });
});

describe('ReviewStages', () => {
  it.each([
    [aPlan(), null],
    [aPlan({ conflicts: ['A'] }), 'conflict'],
    [aPlan({ quotaExceeded: true, conflicts: ['A'] }), 'precheck'],
    [aPlan({ invalid: [{ path: 'a', reason: 'b' }] }), 'precheck'],
  ])('picks the first stage for plan %# -> %s', (plan, expected) => {
    // Arrange
    const sut = new ReviewStages();

    // Act
    const stage = sut.first(plan);

    // Assert
    expect(stage).toBe(expected);
  });
});
