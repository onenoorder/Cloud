import { useCallback, useEffect, useMemo, useState } from 'react';

const toggled = (current: ReadonlySet<string>, id: string): ReadonlySet<string> => {
  const next = new Set(current);
  return next.delete(id) ? next : next.add(id);
};

type SetSelected = (update: (current: ReadonlySet<string>) => ReadonlySet<string>) => void;

function useSelectionActions(setSelected: SetSelected) {
  const toggle = useCallback((id: string) => setSelected((current) => toggled(current, id)), [setSelected]);
  const clear = useCallback(() => setSelected(() => new Set()), [setSelected]);
  const select = useCallback((id: string) => setSelected(() => new Set([id])), [setSelected]);
  return { toggle, clear, select };
}

export function useSelection(resetKey?: string) {
  const [selected, setSelected] = useState<ReadonlySet<string>>(new Set());
  const { toggle, clear, select } = useSelectionActions(setSelected);
  useEffect(() => clear(), [resetKey, clear]);
  return useMemo(() => ({ selected, toggle, clear, select }), [selected, toggle, clear, select]);
}
