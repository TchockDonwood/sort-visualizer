import { useEffect, useState } from 'react';

export function usePlayer(steps, delay) {
  const [index, setIndex] = useState(0);
  const [playing, setPlaying] = useState(false);

  useEffect(() => { setIndex(0); setPlaying(false); }, [steps]);

  useEffect(() => {
    if (!playing || steps.length === 0) return;
    if (index >= steps.length - 1) { setPlaying(false); return; }
    const t = setTimeout(() => setIndex(i => i + 1), delay);
    return () => clearTimeout(t);
  }, [playing, index, delay, steps]);

  return {
    index,
    step: steps[index],
    playing,
    setPlaying,
    next: () => setIndex(i => Math.min(i + 1, steps.length - 1)),
    prev: () => setIndex(i => Math.max(i - 1, 0)),
    reset: () => { setIndex(0); setPlaying(false); }
  };
}