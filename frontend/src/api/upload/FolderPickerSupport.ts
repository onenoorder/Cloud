export class FolderPickerSupport {
  isSupported(document: Document): boolean {
    return 'webkitdirectory' in document.createElement('input');
  }
}
