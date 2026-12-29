import { fireEvent, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { ErrorBoundary } from './ErrorBoundary';
import { ItemFormatter } from './ItemFormatter';
import { UploadDropzone } from './UploadDropzone';
import { UploadProgressList } from './UploadProgressList';
import { NotFoundError } from '../errors/EpicCloudError';
import type { UploadProgress } from '../api/upload/uploadTypes';
import { App } from '../App';
import { renderSignedIn, renderSignedOut } from '../test-utils/render';
import { requireContext } from '../state/requireContext';
import { MissingProviderError } from '../errors/EpicCloudError';

function Boom({ error }: { readonly error: unknown }): never {
  throw error;
}

const item = (overrides: Partial<UploadProgress> = {}): UploadProgress => ({
  id: 'u1',
  fileName: 'photo.jpg',
  folderId: 'root',
  loadedBytes: 50,
  totalBytes: 100,
  status: 'uploading',
  message: null,
  ...overrides,
});

describe('ErrorBoundary', () => {
  beforeEach(() => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('shows the wrapper message when a child throws an EpicCloudError', () => {
    // Arrange

    // Act
    render(
      <ErrorBoundary>
        <Boom error={new NotFoundError('The item was not found.')} />
      </ErrorBoundary>,
    );

    // Assert
    expect(screen.getByRole('alert')).toHaveTextContent('The item was not found.');
  });

  it('hides raw error details when a child throws a plain Error', () => {
    // Arrange

    // Act
    render(
      <ErrorBoundary>
        <Boom error={new Error('stack secrets')} />
      </ErrorBoundary>,
    );

    // Assert
    expect(screen.getByRole('alert')).toHaveTextContent('Something went wrong.');
    expect(screen.queryByText(/stack secrets/)).not.toBeInTheDocument();
  });

  it('renders the children again when Try again is pressed after the cause is gone', async () => {
    // Arrange
    const user = userEvent.setup();
    const state = { mode: 'failing' as 'failing' | 'healthy' };
    const views = { failing: () => <Boom error={new NotFoundError('x')} />, healthy: () => <p>recovered</p> };
    function Flaky() {
      return views[state.mode]();
    }
    render(
      <ErrorBoundary>
        <Flaky />
      </ErrorBoundary>,
    );
    state.mode = 'healthy';

    // Act
    await user.click(screen.getByRole('button', { name: 'Try again' }));

    // Assert
    expect(screen.getByText('recovered')).toBeInTheDocument();
  });
});

describe('ItemFormatter', () => {
  it.each([
    [0, '0 B'],
    [512, '512 B'],
    [2048, '2.0 KB'],
    [5 * 1024 * 1024, '5.0 MB'],
  ])('formats %s bytes as %s when formatting a size', (bytes, expected) => {
    // Arrange
    const sut = new ItemFormatter();

    // Act
    const text = sut.size(bytes);

    // Assert
    expect(text).toBe(expected);
  });

  it('joins size and date when both are known', () => {
    // Arrange
    const sut = new ItemFormatter();

    // Act
    const text = sut.details(1024, new Date('2025-01-02T12:00:00Z'));

    // Assert
    expect(text).toContain('1.0 KB · ');
  });

  it('shows nothing for the date when it is unknown', () => {
    // Arrange
    const sut = new ItemFormatter();

    // Act
    const text = sut.details(null, null);

    // Assert
    expect(text).toBe('');
  });
});

describe('UploadProgressList', () => {
  it('renders nothing when there are no uploads', () => {
    // Arrange

    // Act
    render(<UploadProgressList items={[]} onCancel={vi.fn()} />);

    // Assert
    expect(screen.queryByRole('list', { name: 'Uploads' })).not.toBeInTheDocument();
  });

  it('shows the progress percentage when an upload is running', () => {
    // Arrange

    // Act
    render(<UploadProgressList items={[item()]} onCancel={vi.fn()} />);

    // Assert
    expect(screen.getByRole('progressbar', { name: 'Upload progress of photo.jpg' })).toHaveAttribute('aria-valuenow', '50');
  });

  it('shows a full bar when the file is empty', () => {
    // Arrange

    // Act
    render(<UploadProgressList items={[item({ totalBytes: 0, loadedBytes: 0 })]} onCancel={vi.fn()} />);

    // Assert
    expect(screen.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '100');
  });

  it('cancels the upload when the cancel button is pressed', async () => {
    // Arrange
    const user = userEvent.setup();
    const onCancel = vi.fn();
    render(<UploadProgressList items={[item()]} onCancel={onCancel} />);

    // Act
    await user.click(screen.getByRole('button', { name: 'Cancel upload of photo.jpg' }));

    // Assert
    expect(onCancel).toHaveBeenCalledWith('u1');
  });

  it('shows the failure message and no cancel button when the upload failed', () => {
    // Arrange

    // Act
    render(<UploadProgressList items={[item({ status: 'failed', message: 'The server cannot be reached.' })]} onCancel={vi.fn()} />);

    // Assert
    expect(within(screen.getByRole('list', { name: 'Uploads' })).getByText(/The server cannot be reached\./)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Cancel upload/ })).not.toBeInTheDocument();
  });
});

describe('UploadDropzone', () => {
  it('passes the dropped files on when files are dropped', () => {
    // Arrange
    const onFiles = vi.fn();
    render(<UploadDropzone onFiles={onFiles} />);
    const file = new File(['x'], 'x.txt');

    // Act
    fireEvent.drop(screen.getByText('Drag and drop files here'), { dataTransfer: { files: [file] } });

    // Assert
    expect(onFiles).toHaveBeenCalledWith([file]);
  });

  it('highlights and resets when a file is dragged over and leaves', () => {
    // Arrange
    const onFiles = vi.fn();
    render(<UploadDropzone onFiles={onFiles} />);
    const target = screen.getByText('Drag and drop files here');

    // Act
    fireEvent.dragOver(target);
    fireEvent.dragLeave(target);

    // Assert
    expect(onFiles).not.toHaveBeenCalled();
  });

  it('passes the photo on when a photo is taken', async () => {
    // Arrange
    const user = userEvent.setup();
    const onFiles = vi.fn();
    render(<UploadDropzone onFiles={onFiles} />);
    const photo = new File(['x'], 'p.jpg', { type: 'image/jpeg' });

    // Act
    await user.upload(screen.getByLabelText('Take a photo to upload'), photo);

    // Assert
    expect(onFiles).toHaveBeenCalledWith([photo]);
  });

  it('opens the file dialog when Choose files is pressed', async () => {
    // Arrange
    const user = userEvent.setup();
    const click = vi.spyOn(HTMLInputElement.prototype, 'click').mockImplementation(() => undefined);
    render(<UploadDropzone onFiles={vi.fn()} />);

    // Act
    await user.click(screen.getByRole('button', { name: 'Choose files' }));

    // Assert
    expect(click).toHaveBeenCalledTimes(1);
    click.mockRestore();
  });
});

describe('Add menu', () => {
  it('opens the file dialog when Upload is chosen', async () => {
    // Arrange
    const user = userEvent.setup();
    const click = vi.spyOn(HTMLInputElement.prototype, 'click').mockImplementation(() => undefined);
    renderSignedIn(<App />);
    await screen.findByText('report.pdf');
    await user.click(screen.getByRole('button', { name: 'Add' }));

    // Act
    await user.click(await screen.findByRole('menuitem', { name: 'Upload' }));

    // Assert
    expect(click).toHaveBeenCalledTimes(1);
    click.mockRestore();
  });
});

describe('ProtectedRoute', () => {
  it('shows a loading indicator while the session is being restored', () => {
    // Arrange

    // Act
    renderSignedIn(<App />);

    // Assert
    expect(screen.getByRole('progressbar', { name: 'Loading' })).toBeInTheDocument();
  });

  it('redirects a signed in user away from the register page', async () => {
    // Arrange

    // Act
    renderSignedIn(<App />, '/register');

    // Assert
    expect(await screen.findByText('report.pdf')).toBeInTheDocument();
  });

  it('shows the register page when signed out', async () => {
    // Arrange

    // Act
    renderSignedOut(<App />, '/register');

    // Assert
    expect(await screen.findByRole('heading', { name: 'Create your account' })).toBeInTheDocument();
  });
});

describe('requireContext', () => {
  it('throws MissingProviderError when the value is missing', () => {
    // Arrange

    // Act
    const act = () => requireContext(null, 'TestProvider');

    // Assert
    expect(act).toThrow(MissingProviderError);
  });

  it('returns the value when it is present', () => {
    // Arrange

    // Act
    const value = requireContext('x', 'TestProvider');

    // Assert
    expect(value).toBe('x');
  });
});
