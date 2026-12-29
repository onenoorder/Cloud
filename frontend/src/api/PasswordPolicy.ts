export const MIN_PASSWORD_LENGTH = 12;

export class PasswordPolicy {
  isAcceptable(password: string): boolean {
    return password.length >= MIN_PASSWORD_LENGTH;
  }
}
