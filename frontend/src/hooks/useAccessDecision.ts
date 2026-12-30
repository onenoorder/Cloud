import { useMemo } from 'react';
import { AccessPolicy } from '../api/AccessPolicy';
import type { AccessDecision } from '../api/AccessPolicy';
import { LocalHostDetector } from '../api/LocalHostDetector';
import { useAccount } from './useAccount';

const detector = new LocalHostDetector();

export function useAccessDecision(pathname: string): AccessDecision {
  const { account, error } = useAccount();
  const policy = useMemo(() => new AccessPolicy(detector.isLocal(window.location.hostname)), []);
  return policy.decideFor({ account, error }, pathname);
}
