import { createContext, useContext } from 'react';
import type { ReactNode } from 'react';
import type { ApiServices } from '../api/ApiServicesFactory';
import { requireContext } from './requireContext';

const ApiContext = createContext<ApiServices | null>(null);

interface ApiProviderProps {
  readonly services: ApiServices;
  readonly children: ReactNode;
}

export function ApiProvider({ services, children }: ApiProviderProps) {
  return <ApiContext.Provider value={services}>{children}</ApiContext.Provider>;
}

export function useApi(): ApiServices {
  return requireContext(useContext(ApiContext), 'ApiProvider');
}
