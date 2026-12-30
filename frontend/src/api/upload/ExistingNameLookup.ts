import type { FolderApi } from '../contracts';

export class ExistingNameLookup {
  private readonly listings = new Map<string, Promise<ReadonlySet<string>>>();

  constructor(private readonly folders: Pick<FolderApi, 'list'>) {}

  async hasFile(folderId: string, name: string): Promise<boolean> {
    return (await this.fileNames(folderId)).has(name.toLowerCase());
  }

  private fileNames(folderId: string): Promise<ReadonlySet<string>> {
    const listing = this.listings.get(folderId) ?? this.load(folderId);
    this.listings.set(folderId, listing);
    return listing;
  }

  private load(folderId: string): Promise<ReadonlySet<string>> {
    return this.folders.list(folderId).then((contents) => new Set(contents.files.map((file) => file.name.toLowerCase())));
  }
}
