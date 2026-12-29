import { ValidationError } from '../../errors/EpicCloudError';

export const MAX_NAME_LENGTH = 255;

const FORBIDDEN_CHARACTERS = /[/\\:*?"<>|]/;
const RESERVED_NAMES = /^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])$/i;

interface NameRule {
  readonly message: string;
  readonly isViolatedBy: (name: string) => boolean;
}

const isControlCharacter = (character: string): boolean => {
  const code = character.charCodeAt(0);
  return code < 32 || code === 127;
};

const nameRules: readonly NameRule[] = [
  { message: `Name must be 1-${MAX_NAME_LENGTH} characters.`, isViolatedBy: (n) => n.length === 0 || n.length > MAX_NAME_LENGTH },
  { message: "Name must not be '.' or '..'.", isViolatedBy: (n) => n === '.' || n === '..' },
  { message: 'Name contains a forbidden character.', isViolatedBy: (n) => FORBIDDEN_CHARACTERS.test(n) },
  { message: 'Name contains a control character.', isViolatedBy: (n) => [...n].some(isControlCharacter) },
  { message: 'Name must not end with a space or a dot.', isViolatedBy: (n) => n.endsWith(' ') || n.endsWith('.') },
  { message: 'Name is reserved.', isViolatedBy: (n) => RESERVED_NAMES.test(n.split('.')[0] ?? '') },
];

export class ItemNameValidator {
  firstViolation(name: string): string | null {
    return nameRules.find((rule) => rule.isViolatedBy(name))?.message ?? null;
  }

  isValid(name: string): boolean {
    return this.firstViolation(name) === null;
  }

  assertValid(name: string): void {
    const violation = this.firstViolation(name);
    if (violation !== null) {
      throw new ValidationError(violation);
    }
  }
}
