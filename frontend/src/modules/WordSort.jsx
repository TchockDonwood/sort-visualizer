import { useLayoutEffect, useRef, useState } from 'react';
import gsap from 'gsap';
import { api } from '../api';
import { usePlayer } from '../usePlayer';
import CodeViewer from '../components/CodeViewer';
import Controls from '../components/Controls';

/* ───────────── утилиты ───────────── */
function firstDiff(a, b) {
  const n = Math.min(a.length, b.length);
  for (let i = 0; i < n; i++) if (a[i] !== b[i]) return i;
  return n;
}

/* ───────────── корзины (radix) ───────────── */
function WordBuckets({ state, action }) {
  const { buckets, depth, currentChar, phase } = state;

  return (
    <div className="bucket-view">
      <div className="depth-ruler">
        <span className="depth-label">Позиция буквы:</span>
        <span className="depth-value">{depth + 1}</span>
        {currentChar && (
          <span className="depth-char">
            → «<b>{currentChar === '\0' ? '∅' : currentChar}</b>»
          </span>
        )}
        {phase && <span className={`phase-chip ${phase}`}>{phase}</span>}
      </div>

      <div className="buckets">
        {(buckets ?? []).map(b => (
          <div key={b.key} className="bucket">
            <div className="bucket-head">
              {b.key === '\0' ? '∅' : b.key.toUpperCase()}
            </div>
            <div className="bucket-body">
              {b.ids.map(id => {
                const i = state.ids.indexOf(id);
                if (i === -1) return null; // Защита от рассинхрона
                
                return (
                  <div key={id} className="bucket-word">
                    {state.words[i].split('').map((ch, k) => (
                      <span
                        key={k}
                        className={`letter ${k === depth ? 'active-char' : ''}`}
                      >
                        {ch}
                      </span>
                    ))}
                  </div>
                );
              })}
            </div>
            <div className="bucket-count">{b.ids.length}</div>
          </div>
        ))}
        {!buckets && (
          <div className="bucket-empty">
            Корзины появятся на этапе распределения
          </div>
        )}
      </div>

      <div className="bucket-original">
        <div className="bucket-original-label">Исходный массив</div>
        <WordCards state={state} action={action} />
      </div>
    </div>
  );
}

/* ───────────── карточки слов ───────────── */
function WordCards({ state, action, result }) {
  const els = useRef(new Map());
  const prevRects = useRef(new Map());

  const freqMap = new Map();
  if (action === 'done' && Array.isArray(result)) {
    result.forEach(r => freqMap.set(r.word, r.count));
  }

  useLayoutEffect(() => {
    const now = new Map();
    state.ids.forEach(id => {
      const el = els.current.get(id);
      if (el) now.set(id, el.getBoundingClientRect());
    });

    /* ── FLIP ── */
    state.ids.forEach(id => {
      const el = els.current.get(id);
      const before = prevRects.current.get(id);
      const after = now.get(id);
      if (!el || !before || !after) return;

      const dx = before.left - after.left;
      const dy = before.top - after.top;
      if (Math.abs(dx) < 0.5 && Math.abs(dy) < 0.5) return;

      if (action === 'swap') {
        gsap.fromTo(
          el,
          { x: dx, y: dy, scaleX: 0.88, scaleY: 1.12 },
          {
            x: 0, y: 0, scaleX: 1, scaleY: 1,
            duration: 0.5,
            ease: 'elastic.out(1, 0.55)',
          }
        );

        const ghost = document.createElement('div');
        Object.assign(ghost.style, {
          position: 'fixed',
          left: `${before.left}px`,
          top: `${before.top}px`,
          width: `${before.width}px`,
          height: `${before.height}px`,
          border: '1px dashed rgba(255,255,255,0.25)',
          borderRadius: '10px',
          background: 'rgba(255,255,255,0.04)',
          pointerEvents: 'none',
          zIndex: 0,
        });
        document.body.appendChild(ghost);
        gsap.to(ghost, {
          opacity: 0,
          scale: 0.9,
          duration: 0.5,
          onComplete: () => ghost.remove(),
        });
      } else {
        gsap.fromTo(
          el,
          { x: dx, y: dy },
          { x: 0, y: 0, duration: 0.4, ease: 'power2.out' }
        );
      }
    });

    /* ── compare: bump + пульс различающейся буквы ── */
    if (action === 'compare' && state.highlights?.length === 2) {
      const [ia, ib] = state.highlights;
      const wa = state.words[ia];
      const wb = state.words[ib];
      const diffPos = firstDiff(wa, wb);

      [ia, ib].forEach((idx, k) => {
        const el = els.current.get(state.ids[idx]);
        if (!el) return;

        gsap.fromTo(
          el,
          { scale: 1 },
          {
            scale: 1.06, yoyo: true, repeat: 1,
            duration: 0.15, delay: k * 0.05, ease: 'sine.inOut',
          }
        );

        const letterEl = el.querySelector(`[data-pos="${diffPos}"]`);
        if (letterEl) {
          gsap.fromTo(
            letterEl,
            { color: '#ffffff', textShadow: '0 0 0 rgba(246,173,85,0)' },
            {
              color: '#f6ad55',
              textShadow: '0 0 14px rgba(246,173,85,0.85)',
              duration: 0.35, yoyo: true, repeat: 1, ease: 'sine.out',
            }
          );
        }
      });
    }

    /* ── sorted: каскадное всплытие ── */
    if (action === 'sorted') {
      (state.highlights ?? []).forEach((idx, k) => {
        const el = els.current.get(state.ids[idx]);
        if (!el) return;
        gsap.fromTo(
          el,
          { y: -14, boxShadow: '0 0 0 rgba(79,209,197,0)' },
          {
            y: 0,
            boxShadow: '0 0 22px 4px rgba(79,209,197,0.55)',
            duration: 0.45,
            delay: k * 0.07,
            ease: 'back.out(2)',
            yoyo: true, repeat: 1,
          }
        );
      });
    }

    /* ── done: карточки «оживают» по одной ── */
    if (action === 'done' && Array.isArray(result)) {
      state.ids.forEach((id, i) => {
        const el = els.current.get(id);
        if (!el) return;
        gsap.fromTo(
          el,
          { opacity: 0.4, scale: 0.9 },
          {
            opacity: 1, scale: 1,
            duration: 0.4, delay: i * 0.03, ease: 'back.out(2)',
          }
        );
      });
    }

    prevRects.current = now;
  }, [state.ids, action]);

  return (
    <div className="word-cards">
      {state.ids.map((id, i) => {
        const word = state.words[i];
        const isHL = state.highlights?.includes(i);
        const freq = freqMap.get(word);
        
        // Проверяем, является ли слово опорным элементом (pivot)
        const isPivot = state.pointers?.some(p => p.label === 'pivot' && p.index === i);
        
        // Собираем все указатели для этого индекса
        const idxPointers = state.pointers?.filter(p => p.index === i) || [];

        return (
          <div key={id} className="word-card-wrapper">
            {/* Блок с указателями над карточкой */}
            <div className="word-pointers">
              {idxPointers.map(p => (
                <span key={p.label} className={`word-pointer pointer-${p.label}`}>
                  {p.label}
                </span>
              ))}
            </div>

            <div
              ref={el => {
                if (el) els.current.set(id, el);
                else els.current.delete(id);
              }}
              className={`word-card ${isHL ? 'hl' : ''} ${freq ? 'done' : ''} ${isPivot ? 'pivot' : ''}`}
            >
              <div className="word-letters">
                {word.split('').map((ch, k) => (
                  <span key={k} data-pos={k} className="letter">
                    {ch}
                  </span>
                ))}
              </div>
              <div className="word-meta">
                <span className="word-len">{word.length} симв.</span>
                {freq && (
                  <span className="word-badge" title="Количество вхождений">
                    ×{freq}
                  </span>
                )}
              </div>
            </div>
          </div>
        );
      })}
    </div>
  );
} // <--- ИСПРАВЛЕНО: Добавлена закрывающая скобка для WordCards

/* ───────────── главный компонент ───────────── */
export default function WordSort() {
  const [algorithm, setAlgorithm] = useState('radix');
  const [text, setText] = useState(
    'яблоко арбуз банан апельсин груша арбуз яблоко слива банан'
  );
  const [trace, setTrace] = useState(null);
  const [traceKey, setTraceKey] = useState(0);
  const [delay, setDelay] = useState(400);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const steps = trace?.steps ?? [];
  const player = usePlayer(steps, delay);
  const step = steps[player.index];
  const finished = steps.length > 0 && player.index === steps.length - 1;

  // Radix показывает «корзины» только на шагах distribute/collect
  const isBucketView =
    algorithm === 'radix' &&
    step &&
    (step.action === 'distribute' || step.action === 'collect');

  async function run() {
    setError('');
    setLoading(true);
    try {
      const data = await api.wordTrace(text, algorithm);
      setTrace(data);
      setTraceKey(k => k + 1);
    } catch (e) {
      setError(e.message);
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="module">
      <section className="settings vertical">
        <label className="grow">
          Текст
          <textarea
            value={text}
            onChange={e => setText(e.target.value)}
            rows={4}
          />
        </label>
        <label>
          Алгоритм
          <select
            value={algorithm}
            onChange={e => setAlgorithm(e.target.value)}
          >
            <option value="quick">Быстрая сортировка слов</option>
            <option value="radix">Поразрядная сортировка</option>
          </select>
        </label>
        <button className="primary" onClick={run} disabled={loading}>
          ▶ Запустить
        </button>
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
          {step ? (
            isBucketView ? (
              <WordBuckets
                key={traceKey}
                state={step.dataState}
                action={step.action}
              />
            ) : (
              <WordCards
                key={traceKey}
                state={step.dataState}
                action={step.action}
                result={trace?.result}
              />
            )
          ) : (
            <div className="placeholder">
              Введите текст и нажмите «Запустить»
            </div>
          )}
        </div>

        <div className="code-panel">
          <CodeViewer
            code={trace?.code}
            activeLine={step?.codeLineNumber ?? 0}
          />
        </div>
      </div>

      <div className="explanation">
        {step ? (
          <>
            <span className={`badge ${step.action}`}>{step.action}</span>
            <span>{step.explanation}</span>
          </>
        ) : (
          'Описание шага появится здесь.'
        )}
      </div>

      {finished && trace?.result && (
        <div className="freq-table">
          <h4>Частота слов</h4>
          <table>
            <thead>
              <tr>
                <th>Слово</th>
                <th>Количество</th>
              </tr>
            </thead>
            <tbody>
              {trace.result.map(r => (
                <tr key={r.word}>
                  <td>{r.word}</td>
                  <td>{r.count}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}