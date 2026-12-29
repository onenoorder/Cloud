import { useCallback, useEffect, useMemo, useState } from 'react';

const toggled = (current: ReadonlySet<string>, id: string): ReadonlySet<string> => {
  const next = new Set(current);
  return next.delete(id) ? next : next.add(id);
};

export function useSelection(resetKey?: string) {
  const [selected, setSelected] = useState<ReadonlySet<string>>(new Set());
  const toggle = useCallback((id: string) => setSelected((current) => toggled(current, id)), []);
  const clear = useCallback(() => setSelected(new Set()), []);
  useEffect(() => clear(), [resetKey, clear]);
  return useMemo(() => ({ selected, toggle, clear }), [selected, toggle, clear]);
}
