import { useCallback, useRef } from 'react';
import type { ChangeEvent, RefObject } from 'react';

export interface FilePickerHandle {
  readonly inputRef: RefObject<HTMLInputElement | null>;
  open(): void;
  onChange(event: ChangeEvent<HTMLInputElement>): void;
}

function deliverFiles(event: ChangeEvent<HTMLInputElement>, onFiles: (files: readonly File[]) => void): void {
  onFiles(Array.from(event.target.files ?? []));
  event.target.value = '';
}

export function useFilePicker(onFiles: (files: readonly File[]) => void): FilePickerHandle {
  const inputRef = useRef<HTMLInputElement | null>(null);
  const open = useCallback(() => inputRef.current?.click(), []);
  const onChange = useCallback((event: ChangeEvent<HTMLInputElement>) => deliverFiles(event, onFiles), [onFiles]);
  return { inputRef, open, onChange };
}
