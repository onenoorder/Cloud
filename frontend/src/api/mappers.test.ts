import { create } from '@bufbuild/protobuf';
import { timestampFromDate } from '@bufbuild/protobuf/wkt';
import { AuthResponseSchema } from '../gen/auth_pb';
import { FileItemSchema } from '../gen/files_pb';
import { FolderContentSchema, FolderSchema } from '../gen/folders_pb';
import { AuthSessionMapper, FileItemMapper, FolderContentsMapper, FolderMapper } from './mappers';

describe('mappers', () => {
  it('maps an empty parent id to null when mapping a folder', () => {
    // Arrange
    const sut = new FolderMapper();
    const folder = create(FolderSchema, { id: 'f1', parentId: '', name: 'root', isRoot: true });

    // Act
    const model = sut.toModel(folder);

    // Assert
    expect(model).toEqual({ id: 'f1', parentId: null, name: 'root', isRoot: true });
  });

  it('keeps the parent id when mapping a nested folder', () => {
    // Arrange
    const sut = new FolderMapper();
    const folder = create(FolderSchema, { id: 'f2', parentId: 'f1', name: 'Docs' });

    // Act
    const model = sut.toModel(folder);

    // Assert
    expect(model.parentId).toBe('f1');
  });

  it('converts size and timestamp when mapping a file', () => {
    // Arrange
    const sut = new FileItemMapper();
    const modified = new Date('2025-05-06T07:08:09Z');
    const file = create(FileItemSchema, { id: 'a', folderId: 'f', name: 'n.txt', size: 12n, modifiedAt: timestampFromDate(modified) });

    // Act
    const model = sut.toModel(file);

    // Assert
    expect([model.size, model.modifiedAt?.toISOString()]).toEqual([12, modified.toISOString()]);
  });

  it('maps a missing timestamp to null when mapping a file', () => {
    // Arrange
    const sut = new FileItemMapper();

    // Act
    const model = sut.toModel(create(FileItemSchema, { id: 'a' }));

    // Assert
    expect(model.modifiedAt).toBeNull();
  });

  it('maps folders and files when mapping folder content', () => {
    // Arrange
    const sut = new FolderContentsMapper(new FolderMapper(), new FileItemMapper());
    const content = create(FolderContentSchema, {
      folder: { id: 'r', isRoot: true },
      folders: [{ id: 'f1', name: 'A' }],
      files: [{ id: 'x', name: 'b' }],
    });

    // Act
    const model = sut.toModel(content);

    // Assert
    expect([model.folder.id, model.folders[0]?.name, model.files[0]?.name]).toEqual(['r', 'A', 'b']);
  });

  it('falls back to an empty folder when the content has no folder', () => {
    // Arrange
    const sut = new FolderContentsMapper(new FolderMapper(), new FileItemMapper());

    // Act
    const model = sut.toModel(create(FolderContentSchema));

    // Assert
    expect(model.folder.id).toBe('');
  });

  it('maps tokens and expiry when mapping an auth response', () => {
    // Arrange
    const sut = new AuthSessionMapper();
    const expires = new Date('2030-01-01T00:00:00Z');
    const response = create(AuthResponseSchema, { accessToken: 'a', refreshToken: 'r', userName: 'bob', accessTokenExpiresAt: timestampFromDate(expires) });

    // Act
    const session = sut.toModel(response);

    // Assert
    expect(session).toEqual({ accessToken: 'a', refreshToken: 'r', userName: 'bob', expiresAt: expires });
  });
});
