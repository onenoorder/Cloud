import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { App } from './App';
import type { TestApi } from './test-utils/render';
import type { UploadProgress } from './api/upload/uploadTypes';
import { ConflictError, StorageNotApprovedError } from './errors/EpicCloudError';
import { aCurrentUser, aFile, aFolder, aRootFolder, aUserSummary, someContents } from './test-utils/fakes';
import { createTestApi, createWrapper, renderSignedIn } from './test-utils/render';

type User = ReturnType<typeof userEvent.setup>;

const fileAt = (path: string): File => {
  const file = new File(['x'], path.split('/').pop() ?? path);
  Object.defineProperty(file, 'webkitRelativePath', { value: path });
  return file;
};

const signedInApi = (): TestApi => {
  const api = createTestApi();
  api.store.write('refresh-1');
  completeUploads(api);
  return api;
};

const renderApp = (api: TestApi, route = '/') => render(<App />, { wrapper: createWrapper(api, route) });

const supportFolderPicking = () => Object.defineProperty(HTMLInputElement.prototype, 'webkitdirectory', { value: false, configurable: true });

const completeUploads = (api: TestApi) => {
  const listener = api.folderUploadService.subscribe.mock.calls[0]?.[0];
  api.folderUploadService.upload.mockImplementation(async (request) => {
    const done: UploadProgress = { id: request.id, folderId: request.folderId, fileName: request.file.name, loadedBytes: 1, totalBytes: 1, status: 'done', message: null };
    listener?.(done);
    return aFile();
  });
};

const pickFolder = (files: File[]) => fireEvent.change(screen.getByLabelText('Pick a folder to upload'), { target: { files } });

afterEach(() => {
  Reflect.deleteProperty(HTMLInputElement.prototype, 'webkitdirectory');
  vi.unstubAllGlobals();
});

describe('Admin account', () => {
  const adminApi = () => {
    const api = signedInApi();
    api.auth.getCurrentUser.mockResolvedValue(aCurrentUser({ role: 'admin', userName: 'admin' }));
    api.admin.listUsers.mockResolvedValue([aUserSummary()]);
    return api;
  };

  it('redirects the admin to the user table instead of the file browser', async () => {
    // Arrange
    const api = adminApi();

    // Act
    renderApp(api, '/');

    // Assert
    expect(await screen.findByRole('heading', { name: 'Users' })).toBeInTheDocument();
    expect(api.folders.getRoot).not.toHaveBeenCalled();
  });

  it('shows name, used and quota and the storage access switch when the table is loaded', async () => {
    // Arrange
    renderApp(adminApi(), '/admin');

    // Act
    const row = within(await screen.findByRole('row', { name: /bob/ }));

    // Assert
    expect(row.getByText('1.0 KB / 1.0 MB')).toBeInTheDocument();
    expect(row.getByRole('switch', { name: 'Storage access for bob' })).not.toBeChecked();
  });

  it('grants storage access when the switch is turned on', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = adminApi();
    api.admin.setStorageAccess.mockResolvedValue(aUserSummary({ storageApproved: true }));
    renderApp(api, '/admin');

    // Act
    await user.click(await screen.findByRole('switch', { name: 'Storage access for bob' }));

    // Assert
    await waitFor(() => expect(api.admin.setStorageAccess).toHaveBeenCalledWith('user-1', true));
  });

  it('changes the limit in gigabytes when the admin saves a new value', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = adminApi();
    api.admin.setQuota.mockResolvedValue(aUserSummary());
    renderApp(api, '/admin');
    await user.click(await screen.findByRole('button', { name: 'Change limit of bob' }));

    // Act
    await user.clear(screen.getByLabelText('Limit in GB'));
    await user.type(screen.getByLabelText('Limit in GB'), '20');
    await user.click(screen.getByRole('button', { name: 'Save limit' }));

    // Assert
    await waitFor(() => expect(api.admin.setQuota).toHaveBeenCalledWith('user-1', 20 * 1024 ** 3));
  });

  it('changes the admin password from the admin page', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = adminApi();
    api.auth.changePassword.mockResolvedValue(undefined);
    renderApp(api, '/admin');
    await user.type(await screen.findByLabelText(/current password/i), 'old-password');
    await user.type(screen.getByLabelText(/new password/i), 'a brand new password');

    // Act
    await user.click(screen.getByRole('button', { name: 'Change password' }));

    // Assert
    await waitFor(() => expect(api.auth.changePassword).toHaveBeenCalledWith('old-password', 'a brand new password'));
  });

  it('disables saving the limit when the value is not a number', async () => {
    // Arrange
    const user = userEvent.setup();
    renderApp(adminApi(), '/admin');
    await user.click(await screen.findByRole('button', { name: 'Change limit of bob' }));

    // Act
    await user.clear(screen.getByLabelText('Limit in GB'));
    await user.type(screen.getByLabelText('Limit in GB'), 'abc');

    // Assert
    expect(screen.getByRole('button', { name: 'Save limit' })).toBeDisabled();
  });

  it('deletes the user only after the user name is typed to confirm', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = adminApi();
    api.admin.deleteUser.mockResolvedValue();
    renderApp(api, '/admin');
    await user.click(await screen.findByRole('button', { name: 'Delete bob' }));
    const confirm = screen.getByRole('button', { name: 'Delete user' });

    // Act
    const disabledBefore = confirm.hasAttribute('disabled');
    await user.type(screen.getByLabelText('Type the user name to confirm'), 'bob');
    await user.click(confirm);

    // Assert
    expect(disabledBefore).toBe(true);
    await waitFor(() => expect(api.admin.deleteUser).toHaveBeenCalledWith('user-1'));
  });

  it('closes the delete dialog without deleting when Cancel is pressed', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = adminApi();
    renderApp(api, '/admin');
    await user.click(await screen.findByRole('button', { name: 'Delete bob' }));

    // Act
    await user.click(screen.getByRole('button', { name: 'Cancel' }));

    // Assert
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(api.admin.deleteUser).not.toHaveBeenCalled();
  });

  it('shows the error when the users cannot be loaded', async () => {
    // Arrange
    const api = adminApi();
    api.admin.listUsers.mockRejectedValue(new ConflictError('Users are unavailable.'));

    // Act
    renderApp(api, '/admin');

    // Assert
    expect(await screen.findByText('Users are unavailable.')).toBeInTheDocument();
  });

  it('shows a notice instead of the console when the app is not opened on localhost', async () => {
    // Arrange
    vi.stubGlobal('location', { ...window.location, hostname: 'cloud.example.com' });

    // Act
    renderApp(adminApi(), '/admin');

    // Assert
    expect(await screen.findByText(/only available on localhost/)).toBeInTheDocument();
  });

  it('signs out when Sign out is pressed in the admin bar', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = adminApi();
    api.auth.logout.mockResolvedValue();
    renderApp(api, '/admin');

    // Act
    await user.click(await screen.findByRole('button', { name: 'Sign out' }));

    // Assert
    expect(await screen.findByRole('heading', { name: 'Sign in to EpicCloud' })).toBeInTheDocument();
  });
});

describe('Account gate', () => {
  it('sends a regular user from the admin page to the file browser', async () => {
    // Arrange

    // Act
    renderSignedIn(<App />, '/admin');

    // Assert
    expect(await screen.findByText('report.pdf')).toBeInTheDocument();
  });

  it('shows an error when the account cannot be loaded', async () => {
    // Arrange
    const api = signedInApi();
    api.auth.getCurrentUser.mockRejectedValue(new ConflictError('x'));

    // Act
    renderApp(api);

    // Assert
    expect(await screen.findByText('Your account could not be loaded.')).toBeInTheDocument();
  });

  it('forces a password change and then shows the files when the new password is accepted', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = signedInApi();
    const state = { changed: false };
    api.auth.getCurrentUser.mockImplementation(async () => aCurrentUser({ mustChangePassword: !state.changed }));
    api.auth.changePassword.mockImplementation(async () => {
      state.changed = true;
    });
    renderApp(api);
    await screen.findByRole('heading', { name: 'Choose a new password' });
    await user.type(screen.getByLabelText(/current password/i), 'admin');
    await user.type(screen.getByLabelText(/new password/i), 'a much longer password');

    // Act
    await user.click(screen.getByRole('button', { name: 'Change password' }));

    // Assert
    expect(await screen.findByText('report.pdf')).toBeInTheDocument();
    expect(api.auth.changePassword).toHaveBeenCalledWith('admin', 'a much longer password');
  });

  it('signs out from the forced password page when Sign out is pressed', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = signedInApi();
    api.auth.getCurrentUser.mockResolvedValue(aCurrentUser({ mustChangePassword: true }));
    api.auth.logout.mockResolvedValue();
    renderApp(api);

    // Act
    await user.click(await screen.findByRole('button', { name: 'Sign out' }));

    // Assert
    expect(await screen.findByRole('heading', { name: 'Sign in to EpicCloud' })).toBeInTheDocument();
  });
});

describe('Storage approval', () => {
  const unapprovedApi = () => {
    const api = signedInApi();
    api.auth.getCurrentUser.mockResolvedValue(aCurrentUser({ storageApproved: false }));
    return api;
  };

  it('shows the waiting banner and disables the upload and new folder buttons when not approved', async () => {
    // Arrange
    supportFolderPicking();
    renderApp(unapprovedApi());

    // Act
    await screen.findByText('report.pdf');

    // Assert
    expect(screen.getByText('Waiting for approval by the administrator')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'New folder' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Upload folder' })).toBeDisabled();
    expect(screen.getByRole('button', { name: 'Choose files' })).toBeDisabled();
  });

  it('disables the add menu entries when not approved', async () => {
    // Arrange
    const user = userEvent.setup();
    renderApp(unapprovedApi());
    await screen.findByText('report.pdf');

    // Act
    await user.click(screen.getByRole('button', { name: 'Add' }));

    // Assert
    expect(await screen.findByRole('menuitem', { name: 'New folder' })).toHaveAttribute('aria-disabled', 'true');
    expect(screen.getByRole('menuitem', { name: 'Upload' })).toHaveAttribute('aria-disabled', 'true');
  });

  it('ignores dropped files when not approved', async () => {
    // Arrange
    const api = unapprovedApi();
    renderApp(api);
    await screen.findByText('report.pdf');

    // Act
    fireEvent.drop(screen.getByText('Drag and drop files or folders here'), { dataTransfer: { items: [], files: [new File(['x'], 'a.txt')] } });

    // Assert
    expect(api.uploadService.upload).not.toHaveBeenCalled();
  });

  it('hides the banner when the user is approved', async () => {
    // Arrange
    renderSignedIn(<App />);

    // Act
    await screen.findByText('report.pdf');

    // Assert
    expect(screen.queryByText('Waiting for approval by the administrator')).not.toBeInTheDocument();
  });
});

describe('New folder', () => {
  const nameDialog = async (user: User, name: string) => {
    await user.type(await screen.findByLabelText('Name'), name);
    await user.click(screen.getByRole('button', { name: 'Create' }));
  };

  it('creates the folder and selects it when New folder is chosen from the toolbar', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = signedInApi();
    const created = aFolder({ id: 'new-1', name: 'Fresh' });
    api.folders.create.mockResolvedValue(created);
    api.folders.list.mockResolvedValue(someContents({ folders: [created], files: [] }));
    renderApp(api);
    await screen.findByRole('button', { name: 'New folder' });

    // Act
    await user.click(screen.getByRole('button', { name: 'New folder' }));
    await nameDialog(user, 'Fresh');

    // Assert
    expect(api.folders.create).toHaveBeenCalledWith('root', 'Fresh');
    await waitFor(() => expect(screen.getByRole('checkbox', { name: 'Select Fresh' })).toBeChecked());
  });

  it('shows the server error inline and keeps the dialog open when the name is taken', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = signedInApi();
    api.folders.create.mockRejectedValue(new ConflictError('An item with that name already exists.'));
    renderApp(api);
    await user.click(await screen.findByRole('button', { name: 'New folder' }));

    // Act
    await nameDialog(user, 'Documents');

    // Assert
    expect(await within(screen.getByRole('dialog')).findByText('An item with that name already exists.')).toBeInTheDocument();
  });

  it('validates the name before it is sent when it contains a forbidden character', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = signedInApi();
    renderApp(api);
    await user.click(await screen.findByRole('button', { name: 'New folder' }));

    // Act
    await user.type(await screen.findByLabelText('Name'), 'a:b');

    // Assert
    expect(screen.getByRole('button', { name: 'Create' })).toBeDisabled();
    expect(api.folders.create).not.toHaveBeenCalled();
  });

  it('creates the folder inside the chosen folder when New folder is chosen from its context menu', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = signedInApi();
    api.folders.create.mockResolvedValue(aFolder({ id: 'inner', parentId: 'folder-1', name: 'Inner' }));
    renderApp(api);
    await user.click(await screen.findByRole('button', { name: 'Actions for Documents' }));

    // Act
    await user.click(await screen.findByRole('menuitem', { name: 'New folder' }));
    await nameDialog(user, 'Inner');

    // Assert
    expect(api.folders.create).toHaveBeenCalledWith('folder-1', 'Inner');
  });

  it('does not offer New folder in the context menu of a file', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);

    // Act
    await user.click(await screen.findByRole('button', { name: 'Actions for report.pdf' }));

    // Assert
    expect(await screen.findByRole('menuitem', { name: 'Download' })).toBeInTheDocument();
    expect(screen.queryByRole('menuitem', { name: 'New folder' })).not.toBeInTheDocument();
  });

  it('opens the dialog from the placeholder when the folder is empty', async () => {
    // Arrange
    const user = userEvent.setup();
    const api = signedInApi();
    api.folders.list.mockResolvedValue(someContents({ folder: aRootFolder(), folders: [], files: [] }));
    renderApp(api);

    // Act
    await user.click(await screen.findByRole('button', { name: 'Create folder' }));

    // Assert
    expect(await screen.findByRole('dialog', { name: 'New folder' })).toBeInTheDocument();
  });
});

describe('Folder upload', () => {
  it('hides the folder actions when the browser cannot pick folders', async () => {
    // Arrange
    renderSignedIn(<App />);

    // Act
    await screen.findByText('report.pdf');

    // Assert
    expect(screen.queryByRole('button', { name: 'Upload folder' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Choose folder' })).not.toBeInTheDocument();
  });

  it('creates the folders, uploads the files and shows the summary when a folder is picked', async () => {
    // Arrange
    supportFolderPicking();
    const api = signedInApi();
    renderApp(api);
    await screen.findByText('report.pdf');

    // Act
    pickFolder([fileAt('Trip/a.txt'), fileAt('Trip/sub/b.txt')]);

    // Assert
    expect(await screen.findByText('Upload finished')).toBeInTheDocument();
    expect(screen.getByText('2 uploaded · 0 skipped · 0 failed')).toBeInTheDocument();
    expect(api.folders.ensurePath).toHaveBeenCalledWith('root', ['Trip', 'sub']);
  });

  it('lists the invalid names and uploads only the valid files when the pre-check is confirmed', async () => {
    // Arrange
    supportFolderPicking();
    const user = userEvent.setup();
    const api = signedInApi();
    renderApp(api);
    await screen.findByText('report.pdf');
    pickFolder([fileAt('Trip/bad?.txt'), fileAt('Trip/ok.txt')]);

    // Act
    await user.click(await screen.findByRole('button', { name: 'Skip invalid items and continue' }));

    // Assert
    expect(await screen.findByText('1 uploaded · 1 skipped · 0 failed')).toBeInTheDocument();
  });

  it('uploads nothing when the pre-check is cancelled', async () => {
    // Arrange
    supportFolderPicking();
    const user = userEvent.setup();
    const api = signedInApi();
    renderApp(api);
    await screen.findByText('report.pdf');
    pickFolder([fileAt('Trip/bad?.txt')]);

    // Act
    await user.click(await screen.findByRole('button', { name: 'Cancel' }));

    // Assert
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(api.folders.ensurePath).not.toHaveBeenCalled();
  });

  it.each([
    ['Merge', ['Documents']],
    ['Keep both', ['Documents (1)']],
  ])('asks what to do when the folder exists and uploads accordingly when %s is chosen', async (label, expected) => {
    // Arrange
    supportFolderPicking();
    const user = userEvent.setup();
    const api = signedInApi();
    renderApp(api);
    await screen.findByText('report.pdf');
    pickFolder([fileAt('Documents/a.txt')]);

    // Act
    await user.click(await screen.findByRole('button', { name: label }));

    // Assert
    await waitFor(() => expect(api.folders.ensurePath).toHaveBeenCalledWith('root', expected));
  });

  it('uploads nothing when the conflict dialog is cancelled', async () => {
    // Arrange
    supportFolderPicking();
    const user = userEvent.setup();
    const api = signedInApi();
    renderApp(api);
    await screen.findByText('report.pdf');
    pickFolder([fileAt('Documents/a.txt')]);

    // Act
    await user.click(await screen.findByRole('button', { name: 'Cancel' }));

    // Assert
    expect(api.folders.ensurePath).not.toHaveBeenCalled();
  });

  it('shows the failures and retries them when Retry failed is pressed', async () => {
    // Arrange
    supportFolderPicking();
    const user = userEvent.setup();
    const api = signedInApi();
    api.folders.ensurePath.mockRejectedValueOnce(new ConflictError('A file has that name.'));
    renderApp(api);
    await screen.findByText('report.pdf');
    pickFolder([fileAt('Trip/a.txt')]);
    await screen.findByText('a.txt: A file has that name.');

    // Act
    await user.click(screen.getByRole('button', { name: 'Retry failed' }));

    // Assert
    expect(await screen.findByText('1 uploaded · 0 skipped · 0 failed')).toBeInTheDocument();
  });

  it('closes the panel when Close is pressed after the upload finished', async () => {
    // Arrange
    supportFolderPicking();
    const user = userEvent.setup();
    const api = signedInApi();
    renderApp(api);
    await screen.findByText('report.pdf');
    pickFolder([fileAt('Trip/a.txt')]);
    await screen.findByText('Upload finished');

    // Act
    await user.click(screen.getByRole('button', { name: 'Close' }));

    // Assert
    expect(screen.queryByText('Upload finished')).not.toBeInTheDocument();
  });

  it('stops with a message when the account is not approved on the server', async () => {
    // Arrange
    supportFolderPicking();
    const api = signedInApi();
    api.folders.ensurePath.mockRejectedValue(new StorageNotApprovedError('Waiting for approval.'));
    renderApp(api);
    await screen.findByText('report.pdf');

    // Act
    pickFolder([fileAt('Trip/a.txt')]);

    // Assert
    expect(await screen.findByText('Waiting for approval.')).toBeInTheDocument();
    expect(api.folderUploadService.upload).not.toHaveBeenCalled();
  });

  it('cancels the upload when Cancel upload is pressed', async () => {
    // Arrange
    supportFolderPicking();
    const user = userEvent.setup();
    const api = signedInApi();
    api.folderUploadService.upload.mockReturnValue(new Promise(() => undefined));
    renderApp(api);
    await screen.findByText('report.pdf');
    pickFolder([fileAt('Trip/a.txt')]);

    // Act
    await user.click(await screen.findByRole('button', { name: 'Cancel upload' }));

    // Assert
    expect(await screen.findByText('0 uploaded · 0 skipped · 0 failed · 1 cancelled')).toBeInTheDocument();
  });

  it('reads a dropped folder including its files when a folder is dropped', async () => {
    // Arrange
    const api = signedInApi();
    renderApp(api);
    await screen.findByText('report.pdf');
    const file = { isFile: true, isDirectory: false, name: 'a.txt', file: (ok: (value: File) => void) => ok(new File(['x'], 'a.txt')) };
    const folder = { isFile: false, isDirectory: true, name: 'Dropped', createReader: () => ({ readEntries: (ok: (batch: unknown[]) => void) => ok([]) }) };
    const items = [{ webkitGetAsEntry: () => folder }, { webkitGetAsEntry: () => file }];

    // Act
    fireEvent.drop(screen.getByText('Drag and drop files or folders here'), { dataTransfer: { items, files: [] } });

    // Assert
    await waitFor(() => expect(api.folders.ensurePath).toHaveBeenCalledWith('root', ['Dropped']));
    expect(await screen.findByText('1 uploaded · 0 skipped · 0 failed')).toBeInTheDocument();
  });

  it('uses the plain file upload when only files are dropped', async () => {
    // Arrange
    const api = signedInApi();
    api.uploadService.upload.mockResolvedValue(aFile());
    renderApp(api);
    await screen.findByText('report.pdf');

    // Act
    fireEvent.drop(screen.getByText('Drag and drop files or folders here'), { dataTransfer: { items: [], files: [new File(['x'], 'plain.txt')] } });

    // Assert
    await waitFor(() => expect(api.uploadService.upload).toHaveBeenCalledTimes(1));
    expect(api.folders.ensurePath).not.toHaveBeenCalled();
  });

  it('shows an error when the dropped folder cannot be read', async () => {
    // Arrange
    const api = signedInApi();
    renderApp(api);
    await screen.findByText('report.pdf');
    const broken = { isFile: true, isDirectory: false, name: 'x', file: (_ok: unknown, fail: (cause: unknown) => void) => fail('denied') };

    // Act
    fireEvent.drop(screen.getByText('Drag and drop files or folders here'), { dataTransfer: { items: [{ webkitGetAsEntry: () => broken }], files: [] } });

    // Assert
    expect(await screen.findByText('The dropped folder could not be read.')).toBeInTheDocument();
  });
});
