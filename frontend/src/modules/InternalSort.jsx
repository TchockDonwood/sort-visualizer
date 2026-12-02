import { useLayoutEffect, useMemo, useRef, useState } from 'react';
import gsap from 'gsap';
import { api } from '../api';
import { usePlayer } from '../usePlayer';
import CodeViewer from '../components/CodeViewer';
import Controls from '../components/Controls';
import CountingVisualizer from '../components/CountingVisualizer';
import QuickSortTree from '../components/QuickSortTree';

function BarChart({ state, action }) {
  const els = useRef(new Map());
  const prevRects = useRef(new Map());
  const prevFillRects = useRef(new Map());

  const n = state.ids.length;
  const max = Math.max(...state.array, 1);
  const inRange = (i) =>
    !state.activeRange || (i >= state.activeRange[0] && i <= state.activeRange[1]);
  const isQuickActive = state.stack && state.stack.length > 0;

  const pointerGroups = useMemo(() => {
    const g = {};
    (state.pointers ?? []).forEach(p => {
      (g[p.index] ??= []).push(p);
    });
    return g;
  }, [state.pointers]);

  useLayoutEffect(() => {
    // ── снять новые позиции ──
    const now = new Map();
    const nowFill = new Map();
    state.ids.forEach(id => {
      const el = els.current.get(id);
      if (!el) return;
      now.set(id, el.getBoundingClientRect());
      const fill = el.querySelector('.bar-fill');
      if (fill) nowFill.set(id, fill.getBoundingClientRect());
    });

    // ── FLIP: перестановки ──
    state.ids.forEach(id => {
      const el = els.current.get(id);
      const before = prevRects.current.get(id);
      const after = now.get(id);
      if (!el || !before || !after) return;

      const dx = before.left - after.left;
      if (Math.abs(dx) < 0.5) return;

      if (action === 'swap') {
        gsap.fromTo(el,
          { x: dx, scaleX: 0.85, scaleY: 1.15 },
          { x: 0, scaleX: 1, scaleY: 1, duration: 0.5, ease: 'elastic.out(1, 0.5)' }
        );

        const bf = prevFillRects.current.get(id);
        if (bf) {
          const ghost = document.createElement('div');
          Object.assign(ghost.style, {
            position: 'fixed',
            left: `${bf.left}px`,
            top: `${bf.top}px`,
            width: `${bf.width}px`,
            height: `${bf.height}px`,
            background: 'rgba(255,255,255,0.12)',
            border: '1px dashed rgba(255,255,255,0.25)',
            borderRadius: '8px 8px 2px 2px',
            pointerEvents: 'none',
            zIndex: 0,
          });
          document.body.appendChild(ghost);
          gsap.to(ghost, {
            opacity: 0, scale: 0.9, duration: 0.5,
            onComplete: () => ghost.remove(),
          });
        }
      } else {
        gsap.fromTo(el, { x: dx }, { x: 0, duration: 0.4, ease: 'power2.out' });
      }
    });

    // ── Compare: bump ──
    if (action === 'compare') {
      const hl = state.highlights ?? [];
      if (hl.length >= 2) {
        const [a, b] = hl;
        const dir = a < b ? 1 : -1;
        [a, b].forEach((idx, k) => {
          const el = els.current.get(state.ids[idx]);
          if (!el) return;
          gsap.fromTo(el, { x: 0 }, {
            x: (k === 0 ? dir : -dir) * 4,
            yoyo: true, repeat: 1, duration: 0.12, ease: 'sine.inOut',
          });
        });
      }
    }

    // ── Mark: пульс ──
    if (action === 'mark') {
      (state.highlights ?? []).forEach(idx => {
        const fill = els.current.get(state.ids[idx])?.querySelector('.bar-fill');
        if (!fill) return;
        gsap.fromTo(fill,
          { boxShadow: '0 0 0 0 rgba(255,200,100,0.8)' },
          { boxShadow: '0 0 20px 4px rgba(255,200,100,0)', duration: 0.6 }
        );
      });
    }

    // ── Sorted: каскадное свечение ──
    if (action === 'sorted') {
      (state.highlights ?? []).forEach(idx => {
        const fill = els.current.get(state.ids[idx])?.querySelector('.bar-fill');
        if (!fill) return;
        gsap.fromTo(fill,
          { boxShadow: '0 0 0 0 rgba(79,209,197,0.8)' },
          { boxShadow: '0 0 24px 6px rgba(79,209,197,0)', duration: 0.8 }
        );
      });
    }

    prevRects.current = now;
    prevFillRects.current = nowFill;
  }, [state.ids, action]);

  return (
    <div className="bars-container">
      {[25, 50, 75].map(pct => (
        <div key={pct} className="grid-line" style={{ bottom: `${pct}%` }} />
      ))}
      <div className="baseline" />

      {state.activeRange && (
        <div className="active-range" style={{
          left: `${(state.activeRange[0] / n) * 100}%`,
          width: `${((state.activeRange[1] - state.activeRange[0] + 1) / n) * 100}%`,
        }} />
      )}

      {isQuickActive && (
        <div className="recursion-stack">
          {state.stack.map((f, i) => (
            <span key={i}
                  className={`stack-chip ${i === state.stack.length - 1 ? 'active' : ''}`}>
              [{f.lo}..{f.hi}]
            </span>
          ))}
        </div>
      )}

      <div className="bars">
        {state.ids.map((id, i) => {
          const value = state.array[i];
          const height = Math.max(10, (value / max) * 100);
          const isHL = state.highlights?.includes(i);
          const isSorted = state.sorted?.includes(i);
          const isPivot = state.pointers?.some(p => p.label === 'pivot' && p.index === i);
          const dim = !inRange(i) && !isSorted;

          return (
            <div key={id}
                 ref={el => {
                   if (el) els.current.set(id, el);
                   else els.current.delete(id);
                 }}
                 className={[
                   'bar',
                   isHL ? `hl ${action}` : '',
                   isSorted ? 'sorted' : '',
                   dim ? 'dim' : '',
                   isPivot ? 'pivot' : '',
                 ].filter(Boolean).join(' ')}
                 style={{
                   width: `${100 / n}%`,
                   left: `${(i * 100) / n}%`,
                 }}>
              <div className="bar-fill" style={{ height: `${height}%` }}>
                <span className="bar-value">{value}</span>
              </div>
              <span className="bar-index">{i}</span>
            </div>
          );
        })}
      </div>

      <div className="pointers-layer">
        {Object.entries(pointerGroups).flatMap(([idxStr, ptrs]) => {
          const idx = parseInt(idxStr, 10);
          const height = Math.max(10, (state.array[idx] / max) * 100);
          return ptrs.map((p, k) => (
            <div key={`${idx}-${p.label}`}
                 className={`pointer pointer-${p.label}`}
                 style={{
                   left: `${(idx / n) * 100}%`,
                   width: `${100 / n}%`,
                   bottom: `calc(${height}% + ${6 + k * 22}px)`,
                 }}>
              <span className="pointer-label">{p.label}</span>
              <span className="pointer-arrow">▼</span>
            </div>
          ));
        })}
      </div>
    </div>
  );
}

export default function InternalSort() {
  const [algorithm, setAlgorithm] = useState('quick');
  const [size, setSize] = useState(20);
  const [manual, setManual] = useState('');
  const [trace, setTrace] = useState(null);
  const [traceKey, setTraceKey] = useState(0);
  const [delay, setDelay] = useState(400);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const steps = trace?.steps ?? [];
  const player = usePlayer(steps, delay);
  const step = steps[player.index];

  async function run(array) {
    setError('');
    setLoading(true);
    try {
      const data = await api.internalTrace(algorithm, array);
      setTrace(data);
      setTraceKey(k => k + 1);
    } catch (e) {
      setError(e.message);
    } finally {
      setLoading(false);
    }
  }

  function generate() {
    // counting: маленький диапазон, чтобы не было гигантского счётчика
    const range = algorithm === 'counting' ? 15 : 99;
    const arr = Array.from({ length: size }, () => Math.floor(Math.random() * range) + 1);
    run(arr);
  }

  function runManual() {
    const arr = manual.split(/[\s,]+/).filter(Boolean).map(Number);
    if (arr.length < 2) return setError('Введите минимум 2 числа.');
    if (arr.length > 50) return setError('Максимум 50 чисел.');
    if (arr.some(Number.isNaN)) return setError('Допускаются только целые числа.');
    if (algorithm === 'counting') {
      const range = Math.max(...arr) - Math.min(...arr) + 1;
      if (range > 100)
        return setError(`Слишком большой диапазон (${range}). Максимум 100.`);
    }
    run(arr);
  }

  return (
    <div className="module">
      <section className="settings">
        <label>Алгоритм
          <select value={algorithm} onChange={e => setAlgorithm(e.target.value)}>
            <option value="selection">Сортировка выбором</option>
            <option value="quick">Быстрая сортировка</option>
            <option value="shaker">Шейкерная сортировка</option>
            <option value="counting">Сортировка подсчётом</option>
          </select>
        </label>

        <label>Размер массива: <b>{size}</b>
          <input type="range" min="5" max="50" value={size}
                 onChange={e => setSize(Number(e.target.value))} />
        </label>

        <button className="primary" onClick={generate} disabled={loading}>
          🎲 Сгенерировать
        </button>

        <label className="manual">Ручной ввод
          <input value={manual} onChange={e => setManual(e.target.value)}
                 placeholder="5, 2, 9, 1, 7" />
        </label>
        <button onClick={runManual} disabled={loading}>Запустить</button>
      </section>

      {error && <div className="error">{error}</div>}

      <Controls
        index={player.index}
        total={steps.length}
        playing={player.playing}
        delay={delay}
        setDelay={setDelay}
        onPlay={() => player.setPlaying(p => !p)}
        onPrev={player.prev}
        onNext={player.next}
        onReset={player.reset}
      />

      <div className="workspace">
        <div className="viz-panel">
          {step
            ? (algorithm === 'quick'
                ? <QuickSortTree key={traceKey} state={step.dataState} action={step.action} />
                : step.dataState?.type === 'counting'
                  ? <CountingVisualizer state={step.dataState} />
                  : <BarChart key={traceKey} state={step.dataState} action={step.action} />)
            : <div className="placeholder">Задайте массив и нажмите «Сгенерировать»</div>}
          {trace && <div className="algo-title">{trace.algorithmTitle}</div>}
        </div>

        <div className="code-panel">
          <CodeViewer code={trace?.code} activeLine={step?.codeLineNumber ?? 0} />
        </div>
      </div>

      <div className="explanation">
        {step ? (
          <>
            <span className={`badge ${step.action}`}>{step.action}</span>
            <span>{step.explanation}</span>
          </>
        ) : 'Описание шага появится здесь.'}
      </div>
    </div>
  );
}