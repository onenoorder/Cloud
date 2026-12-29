import type { FileSaver } from './contracts';

export interface ObjectUrlApi {
  createObjectURL(blob: Blob): string;
  revokeObjectURL(url: string): void;
}

export class BrowserFileSaver implements FileSaver {
  constructor(
    private readonly document: Document,
    private readonly urls: ObjectUrlApi,
  ) {}

  save(blob: Blob, fileName: string): void {
    const url = this.urls.createObjectURL(blob);
    this.click(this.createAnchor(url, fileName));
    this.urls.revokeObjectURL(url);
  }

  private createAnchor(url: string, fileName: string): HTMLAnchorElement {
    const anchor = this.document.createElement('a');
    anchor.href = url;
    anchor.download = fileName;
    return anchor;
  }

  private click(anchor: HTMLAnchorElement): void {
    this.document.body.appendChild(anchor);
    anchor.click();
    anchor.remove();
  }
}
