export const folderKeys = {
  all: ['folder'] as const,
  root: ['folder', 'root'] as const,
  contents: (folderId: string) => ['folder', 'contents', folderId] as const,
  path: (folderId: string) => ['folder', 'path', folderId] as const,
};
