import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { App } from './App';
import { NetworkError, UnauthorizedError } from './errors/EpicCloudError';
import { aFile, aFolder, aRootFolder, aSession, someContents } from './test-utils/fakes';
import { createTestApi, createWrapper, renderSignedIn, renderSignedOut } from './test-utils/render';

const openRowMenu = async (user: ReturnType<typeof userEvent.setup>, name: string) => {
  await user.click(await screen.findByRole('button', { name: `Actions for ${name}` }));
};

describe('App routing', () => {
  it('shows the sign in page when the user is signed out', async () => {
    // Arrange

    // Act
    renderSignedOut(<App />);

    // Assert
    expect(await screen.findByRole('heading', { name: 'Sign in to EpicCloud' })).toBeInTheDocument();
  });

  it('redirects unknown routes to the browser when the user is signed in', async () => {
    // Arrange

    // Act
    renderSignedIn(<App />, '/nowhere');

    // Assert
    expect(await screen.findByText('report.pdf')).toBeInTheDocument();
  });

  it('shows the sign in page when the stored session cannot be restored', async () => {
    // Arrange
    const api = createTestApi();
    api.store.write('stale-token');
    api.auth.refreshToken.mockRejectedValue(new UnauthorizedError('no'));

    // Act
    render(<App />, { wrapper: createWrapper(api) });

    // Assert
    expect(await screen.findByRole('heading', { name: 'Sign in to EpicCloud' })).toBeInTheDocument();
  });
});

describe('Login page', () => {
  it('signs in and shows the files when valid credentials are submitted', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedOut(<App />);
    api.auth.login.mockResolvedValue(aSession());
    await user.type(await screen.findByLabelText(/username/i), 'alice');
    await user.type(screen.getByLabelText(/password/i), 'correct horse battery');

    // Act
    await user.click(screen.getByRole('button', { name: 'Sign in' }));

    // Assert
    expect(await screen.findByText('report.pdf')).toBeInTheDocument();
    expect(api.auth.login).toHaveBeenCalledWith('alice', 'correct horse battery');
  });

  it('shows the wrapper message when the login is rejected', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedOut(<App />);
    api.auth.login.mockRejectedValue(new UnauthorizedError('Please sign in again.'));
    await user.type(await screen.findByLabelText(/username/i), 'alice');
    await user.type(screen.getByLabelText(/password/i), 'wrong');

    // Act
    await user.click(screen.getByRole('button', { name: 'Sign in' }));

    // Assert
    expect(await screen.findByRole('alert')).toHaveTextContent('Please sign in again.');
  });

  it('shows a generic message when the failure is not an EpicCloudError', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedOut(<App />);
    api.auth.login.mockRejectedValue(new Error('internal secret'));
    await user.type(await screen.findByLabelText(/username/i), 'alice');
    await user.type(screen.getByLabelText(/password/i), 'wrong');

    // Act
    await user.click(screen.getByRole('button', { name: 'Sign in' }));

    // Assert
    expect(await screen.findByRole('alert')).toHaveTextContent('Something went wrong.');
  });
});

describe('Register page', () => {
  it('registers and signs in when the form is submitted with a long password', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedOut(<App />, '/register');
    api.auth.register.mockResolvedValue(aSession());
    await user.type(await screen.findByLabelText(/username/i), 'alice');
    await user.type(screen.getByLabelText(/password/i), 'a very long password');

    // Act
    await user.click(screen.getByRole('button', { name: 'Register' }));

    // Assert
    expect(await screen.findByText('report.pdf')).toBeInTheDocument();
  });

  it('shows the password length hint when the page is rendered', async () => {
    // Arrange

    // Act
    renderSignedOut(<App />, '/register');

    // Assert
    expect(await screen.findByText('At least 12 characters')).toBeInTheDocument();
  });

  it('links to the sign in page when the user already has an account', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedOut(<App />, '/register');

    // Act
    await user.click(await screen.findByRole('link', { name: /already have an account/i }));

    // Assert
    expect(await screen.findByRole('heading', { name: 'Sign in to EpicCloud' })).toBeInTheDocument();
  });
});

describe('Browser page', () => {
  it('lists folders and files of the root when signed in', async () => {
    // Arrange

    // Act
    renderSignedIn(<App />);

    // Assert
    expect(await screen.findByText('report.pdf')).toBeInTheDocument();
    expect(within(screen.getByRole('main')).getByText('Documents')).toBeInTheDocument();
  });

  it('opens a folder when its row is clicked', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    const list = await screen.findByRole('list', { name: 'Files and folders' });

    // Act
    await user.click(within(list).getByText('Documents'));

    // Assert
    await waitFor(() => expect(api.folders.list).toHaveBeenCalledWith('folder-1'));
  });

  it('shows the breadcrumb of a nested folder when navigating directly', async () => {
    // Arrange
    const { api } = renderSignedIn(<App />, '/folders/folder-1');
    const byId: Record<string, ReturnType<typeof someContents>> = {
      'folder-1': someContents({ folder: aFolder(), folders: [], files: [] }),
      root: someContents({ folder: aRootFolder() }),
    };
    api.folders.list.mockImplementation(async (id) => byId[id] ?? byId.root!);

    // Act
    const breadcrumb = await screen.findByRole('navigation', { name: 'Breadcrumb' });

    // Assert
    expect(await within(breadcrumb).findByText('My files')).toBeInTheDocument();
  });

  it('navigates back to the root when the root breadcrumb is clicked', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />, '/folders/folder-1');
    const breadcrumb = await screen.findByRole('navigation', { name: 'Breadcrumb' });

    // Act
    await user.click(await within(breadcrumb).findByRole('button', { name: 'My files' }));

    // Assert
    await waitFor(() => expect(api.folders.list).toHaveBeenCalledWith('root'));
  });

  it('shows an empty message when the folder has no items', async () => {
    // Arrange
    const { api } = renderSignedIn(<App />);
    api.folders.list.mockResolvedValue(someContents({ folders: [], files: [] }));

    // Act
    const message = await screen.findByText('This folder is empty.');

    // Assert
    expect(message).toBeInTheDocument();
  });

  it('shows the wrapper message when listing the folder fails', async () => {
    // Arrange
    const { api } = renderSignedIn(<App />);
    api.folders.list.mockRejectedValue(new NetworkError('The server cannot be reached.'));

    // Act
    const alert = await screen.findByRole('alert');

    // Assert
    expect(alert).toHaveTextContent('The server cannot be reached.');
  });

  it('filters the items by name when text is typed into the search field', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);
    await screen.findByText('report.pdf');

    // Act
    await user.type(screen.getByRole('searchbox', { name: 'Search this folder' }), 'repo');

    // Assert
    await waitFor(() => expect(within(screen.getByRole('main')).queryByText('Documents')).not.toBeInTheDocument());
    expect(screen.getByText('report.pdf')).toBeInTheDocument();
  });

  it('renames a file when a valid name is submitted', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    api.files.rename.mockResolvedValue(aFile({ name: 'new.pdf' }));
    await openRowMenu(user, 'report.pdf');
    await user.click(await screen.findByRole('menuitem', { name: 'Rename' }));
    const input = await screen.findByLabelText('Name');

    // Act
    await user.clear(input);
    await user.type(input, 'new.pdf');
    await user.click(screen.getByRole('button', { name: 'Rename' }));

    // Assert
    await waitFor(() => expect(api.files.rename).toHaveBeenCalledWith('file-1', 'new.pdf'));
  });

  it('renames a folder when a valid name is submitted', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    api.folders.rename.mockResolvedValue(aFolder({ name: 'Docs' }));
    await openRowMenu(user, 'Documents');
    await user.click(await screen.findByRole('menuitem', { name: 'Rename' }));
    const input = await screen.findByLabelText('Name');

    // Act
    await user.clear(input);
    await user.type(input, 'Docs');
    await user.click(screen.getByRole('button', { name: 'Rename' }));

    // Assert
    await waitFor(() => expect(api.folders.rename).toHaveBeenCalledWith('folder-1', 'Docs'));
  });

  it('disables confirmation and explains the rule when the name is invalid', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);
    await openRowMenu(user, 'report.pdf');
    await user.click(await screen.findByRole('menuitem', { name: 'Rename' }));
    const input = await screen.findByLabelText('Name');

    // Act
    await user.clear(input);
    await user.type(input, 'a/b');

    // Assert
    expect(screen.getByRole('button', { name: 'Rename' })).toBeDisabled();
    expect(screen.getByText('Name contains a forbidden character.')).toBeInTheDocument();
  });

  it('deletes a file when the confirmation dialog is accepted', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    api.files.remove.mockResolvedValue(undefined);
    await openRowMenu(user, 'report.pdf');
    await user.click(await screen.findByRole('menuitem', { name: 'Delete' }));

    // Act
    await user.click(await within(await screen.findByRole('dialog')).findByRole('button', { name: 'Delete' }));

    // Assert
    await waitFor(() => expect(api.files.remove).toHaveBeenCalledWith('file-1'));
  });

  it('deletes a folder when the confirmation dialog is accepted', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    api.folders.remove.mockResolvedValue(undefined);
    await openRowMenu(user, 'Documents');
    await user.click(await screen.findByRole('menuitem', { name: 'Delete' }));

    // Act
    await user.click(await within(await screen.findByRole('dialog')).findByRole('button', { name: 'Delete' }));

    // Assert
    await waitFor(() => expect(api.folders.remove).toHaveBeenCalledWith('folder-1'));
  });

  it('keeps the file when the delete confirmation is cancelled', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    await openRowMenu(user, 'report.pdf');
    await user.click(await screen.findByRole('menuitem', { name: 'Delete' }));

    // Act
    await user.click(await within(await screen.findByRole('dialog')).findByRole('button', { name: 'Cancel' }));

    // Assert
    expect(api.files.remove).not.toHaveBeenCalled();
  });

  it('downloads a file when Download is chosen from the menu', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    await openRowMenu(user, 'report.pdf');

    // Act
    await user.click(await screen.findByRole('menuitem', { name: 'Download' }));

    // Assert
    await waitFor(() => expect(api.saver.save).toHaveBeenCalledWith(expect.any(Blob), 'report.pdf'));
  });

  it('offers no download for folders when the menu is opened on a folder', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);

    // Act
    await openRowMenu(user, 'Documents');

    // Assert
    expect(screen.queryByRole('menuitem', { name: 'Download' })).not.toBeInTheDocument();
  });

  it('moves a file to the picked folder when Move is confirmed', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    api.files.move.mockResolvedValue(aFile());
    await openRowMenu(user, 'report.pdf');
    await user.click(await screen.findByRole('menuitem', { name: 'Move' }));
    const dialog = await screen.findByRole('dialog');

    // Act
    await user.click(await within(dialog).findByText('My files'));
    await user.click(within(dialog).getByRole('button', { name: 'Move here' }));

    // Assert
    await waitFor(() => expect(api.files.move).toHaveBeenCalledWith('file-1', 'root'));
  });

  it('moves a folder to the picked folder when Move is confirmed', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    api.folders.move.mockResolvedValue(aFolder());
    await openRowMenu(user, 'Documents');
    await user.click(await screen.findByRole('menuitem', { name: 'Move' }));
    const dialog = await screen.findByRole('dialog');

    // Act
    await user.click(await within(dialog).findByText('My files'));
    await user.click(within(dialog).getByRole('button', { name: 'Move here' }));

    // Assert
    await waitFor(() => expect(api.folders.move).toHaveBeenCalledWith('folder-1', 'root'));
  });

  it('creates a folder in the current folder when New folder is submitted', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    api.folders.create.mockResolvedValue(aFolder({ name: 'Reports' }));
    await screen.findByText('report.pdf');
    await user.click(screen.getByRole('button', { name: 'Add' }));
    await user.click(await screen.findByRole('menuitem', { name: 'New folder' }));

    // Act
    await user.type(await screen.findByLabelText('Name'), 'Reports');
    await user.click(screen.getByRole('button', { name: 'Create' }));

    // Assert
    await waitFor(() => expect(api.folders.create).toHaveBeenCalledWith('root', 'Reports'));
  });

  it('uploads the chosen files into the current folder when the picker is used', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    api.uploadService.upload.mockResolvedValue(aFile());
    const file = new File(['hello'], 'hello.txt', { type: 'text/plain' });
    await screen.findByText('report.pdf');

    // Act
    await user.upload(screen.getByLabelText('Choose files to upload'), file);

    // Assert
    await waitFor(() => expect(api.uploadService.upload.mock.calls[0]?.[0]).toMatchObject({ file, folderId: 'root' }));
  });

  it('shows the selection bar and deletes the selection when the checkbox is used', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    api.files.remove.mockResolvedValue(undefined);
    await user.click(await screen.findByRole('checkbox', { name: 'Select report.pdf' }));

    // Act
    await user.click(screen.getByRole('button', { name: 'Delete selected' }));
    await user.click(within(await screen.findByRole('dialog')).getByRole('button', { name: 'Delete' }));

    // Assert
    await waitFor(() => expect(api.files.remove).toHaveBeenCalledWith('file-1'));
  });

  it('clears the selection when Clear selection is pressed', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);
    await user.click(await screen.findByRole('checkbox', { name: 'Select report.pdf' }));

    // Act
    await user.click(screen.getByRole('button', { name: 'Clear selection' }));

    // Assert
    expect(screen.queryByText('1 selected')).not.toBeInTheDocument();
  });

  it('toggles the selection when a file row is clicked', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);

    // Act
    await user.click(await screen.findByText('report.pdf'));

    // Assert
    expect(await screen.findByText('1 selected')).toBeInTheDocument();
  });

  it('asks to delete several items when multiple rows are selected', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);
    await user.click(await screen.findByRole('checkbox', { name: 'Select report.pdf' }));
    await user.click(screen.getByRole('checkbox', { name: 'Select Documents' }));

    // Act
    await user.click(screen.getByRole('button', { name: 'Delete selected' }));

    // Assert
    expect(await screen.findByText('Delete 2 items? This cannot be undone.')).toBeInTheDocument();
  });
});

describe('App shell', () => {
  it('signs out and returns to the sign in page when Sign out is chosen', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    api.auth.logout.mockResolvedValue(undefined);
    await user.click(await screen.findByRole('button', { name: 'User menu' }));

    // Act
    await user.click(await screen.findByRole('menuitem', { name: 'Sign out' }));

    // Assert
    expect(await screen.findByRole('heading', { name: 'Sign in to EpicCloud' })).toBeInTheDocument();
  });

  it('opens the settings page when Settings is chosen from the user menu', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);
    await user.click(await screen.findByRole('button', { name: 'User menu' }));

    // Act
    await user.click(await screen.findByRole('menuitem', { name: 'Settings' }));

    // Assert
    expect(await screen.findByRole('heading', { name: 'Settings' })).toBeInTheDocument();
  });

  it('opens the navigation drawer and navigates when a folder is chosen on mobile', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />);
    await screen.findByText('report.pdf');
    await user.click(screen.getByRole('button', { name: 'Open navigation' }));

    // Act
    await user.click(await within(await screen.findByRole('navigation', { name: 'Folders' })).findByText('Documents'));

    // Assert
    await waitFor(() => expect(api.folders.list).toHaveBeenCalledWith('folder-1'));
  });

  it('collapses and expands the tree when the chevron is pressed', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);
    await screen.findByText('report.pdf');
    await user.click(screen.getByRole('button', { name: 'Open navigation' }));
    const tree = await screen.findByRole('navigation', { name: 'Folders' });
    await within(tree).findByText('Documents');

    // Act
    await user.click(within(tree).getByRole('button', { name: 'Collapse My files' }));

    // Assert
    await waitFor(() => expect(within(tree).queryByText('Documents')).not.toBeInTheDocument());
  });

  it('goes to the settings page when the bottom navigation is used', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);

    // Act
    await user.click(await screen.findByRole('link', { name: 'Settings' }));

    // Assert
    expect(await screen.findByRole('heading', { name: 'Settings' })).toBeInTheDocument();
  });

  it('switches to dark mode when the toggle is pressed', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);

    // Act
    await user.click(await screen.findByRole('button', { name: 'Toggle dark mode' }));

    // Assert
    expect(getComputedStyle(document.body).backgroundColor).toBe('rgb(10, 25, 41)');
  });

  it('switches back to light mode when the toggle is pressed twice', async () => {
    // Arrange
    const user = userEvent.setup();
    renderSignedIn(<App />);
    const toggle = await screen.findByRole('button', { name: 'Toggle dark mode' });
    await user.click(toggle);

    // Act
    await user.click(screen.getByRole('button', { name: 'Toggle dark mode' }));

    // Assert
    expect(getComputedStyle(document.body).backgroundColor).toBe('rgb(227, 242, 253)');
  });
});

describe('Settings page', () => {
  it('rejects a short new password when the form is submitted', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />, '/settings');
    await user.type(await screen.findByLabelText(/current password/i), 'old-password');
    await user.type(screen.getByLabelText(/new password/i), 'short');

    // Act
    await user.click(screen.getByRole('button', { name: 'Change password' }));

    // Assert
    expect(await screen.findByRole('alert')).toHaveTextContent('The new password is too short.');
    expect(api.auth.changePassword).not.toHaveBeenCalled();
  });

  it('changes the password and confirms when the form is valid', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />, '/settings');
    api.auth.changePassword.mockResolvedValue(undefined);
    await user.type(await screen.findByLabelText(/current password/i), 'old-password');
    await user.type(screen.getByLabelText(/new password/i), 'a brand new password');

    // Act
    await user.click(screen.getByRole('button', { name: 'Change password' }));

    // Assert
    expect(await screen.findByText('Password changed.')).toBeInTheDocument();
    expect(api.auth.changePassword).toHaveBeenCalledWith('old-password', 'a brand new password');
  });

  it('signs out when the Sign out button is pressed', async () => {
    // Arrange
    const user = userEvent.setup();
    const { api } = renderSignedIn(<App />, '/settings');
    api.auth.logout.mockResolvedValue(undefined);

    // Act
    await user.click(await screen.findByRole('button', { name: 'Sign out' }));

    // Assert
    expect(await screen.findByRole('heading', { name: 'Sign in to EpicCloud' })).toBeInTheDocument();
  });
});
