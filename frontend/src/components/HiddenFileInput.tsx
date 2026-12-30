import type { ChangeEventHandler, RefObject } from 'react';

export interface HiddenFileInputProps {
  readonly inputRef: RefObject<HTMLInputElement | null>;
  readonly onChange: ChangeEventHandler<HTMLInputElement>;
  readonly label: string;
  readonly capture?: 'environment';
  readonly accept?: string;
  readonly directory?: boolean;
}

const DIRECTORY_ATTRIBUTES: Record<string, string> = { webkitdirectory: '' };

export function HiddenFileInput({ inputRef, onChange, label, capture, accept, directory = false }: HiddenFileInputProps) {
  const extra = directory ? DIRECTORY_ATTRIBUTES : {};
  return <input ref={inputRef} type="file" multiple={capture === undefined} hidden accept={accept} capture={capture} onChange={onChange} aria-label={label} {...extra} />;
}
