import type { CurrentUserModel } from './models';

export type AccessDecision = 'loading' | 'error' | 'change-password' | 'go-admin' | 'go-home' | 'remote-admin' | 'allow';

export interface AccountState {
  readonly account: CurrentUserModel | null;
  readonly error: unknown;
}

const ADMIN_PATH = '/admin';

type Audience = 'forced' | 'admin' | 'user';

export class AccessPolicy {
  constructor(private readonly isLocalHost: boolean) {}

  decideFor(state: AccountState, pathname: string): AccessDecision {
    const decided = state.account === null ? null : this.decide(state.account, pathname);
    return decided ?? (state.error === null ? 'loading' : 'error');
  }

  private decide(account: CurrentUserModel, pathname: string): AccessDecision {
    const audience: Audience = account.mustChangePassword ? 'forced' : account.role;
    const onAdminPath = pathname.startsWith(ADMIN_PATH);
    return this.rules[audience](onAdminPath);
  }

  private readonly rules: Record<Audience, (onAdminPath: boolean) => AccessDecision> = {
    forced: () => 'change-password',
    admin: (onAdminPath) => this.forAdmin(onAdminPath),
    user: (onAdminPath) => (onAdminPath ? 'go-home' : 'allow'),
  };

  private forAdmin(onAdminPath: boolean): AccessDecision {
    const local: AccessDecision = onAdminPath ? 'allow' : 'go-admin';
    return this.isLocalHost ? local : 'remote-admin';
  }
}
