import { useContext } from 'react';
import { AuthContext } from '../state/AuthContext';
import type { AuthContextValue } from '../state/AuthContext';
import { requireContext } from '../state/requireContext';

export function useAuth(): AuthContextValue {
  return requireContext(useContext(AuthContext), 'AuthProvider');
}
