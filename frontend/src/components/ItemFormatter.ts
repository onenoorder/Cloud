const UNITS = ['B', 'KB', 'MB', 'GB', 'TB'];
const STEP = 1024;

export class ItemFormatter {
  size(bytes: number): string {
    const exponent = Math.min(UNITS.length - 1, Math.floor(Math.log(Math.max(bytes, 1)) / Math.log(STEP)));
    const value = bytes / STEP ** exponent;
    return `${exponent === 0 ? value : value.toFixed(1)} ${UNITS[exponent]}`;
  }

  date(value: Date | null): string {
    return value === null ? '' : value.toLocaleDateString();
  }

  details(size: number | null, modifiedAt: Date | null): string {
    const parts = [size === null ? '' : this.size(size), this.date(modifiedAt)];
    return parts.filter((part) => part !== '').join(' · ');
  }
}
