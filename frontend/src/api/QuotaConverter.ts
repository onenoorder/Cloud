const BYTES_PER_GIGABYTE = 1024 ** 3;

export class QuotaConverter {
  toBytes(gigabytes: string): number | null {
    const text = gigabytes.trim().replace(',', '.');
    const bytes = Math.round(Number(text) * BYTES_PER_GIGABYTE);
    return text !== '' && Number.isSafeInteger(bytes) && bytes >= 0 ? bytes : null;
  }

  toGigabytes(bytes: number): string {
    return String(Math.round((bytes / BYTES_PER_GIGABYTE) * 100) / 100);
  }
}
