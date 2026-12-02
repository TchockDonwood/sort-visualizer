import { useLayoutEffect, useRef, useState } from 'react';
import gsap from 'gsap';
import { api } from '../api';
import { usePlayer } from '../usePlayer';
import CodeViewer from '../components/CodeViewer';
import Controls from '../components/Controls';

function RowCard({ row, keyIndex, highlight }) {
  return (
    <div className={`row-card ${highlight ? 'hl' : ''}`}>
      {row.map((cell, i) => (
        <span key={i} className={i === keyIndex ? 'cell key' : 'cell'}>{cell}</span>
      ))}
    </div>
  );
}

function RowList({ ids, state, highlightAll, runs, runIndices }) {
  const palette = ['#4fd1c5', '#b794f4', '#f6ad55', '#ff8db4', '#7dd3fc', '#f6e05e'];

  if (runs && runs.length > 0) {
    return (
      <div className="row-list">
        {runs.map((run, runIdx) => {
          // Используем оригинальный индекс для цвета и подписи, чтобы они совпадали с файлом A
          const originalIdx = runIndices ? runIndices[runIdx] : runIdx;
          const color = palette[originalIdx % palette.length];
          return (
            <div key={originalIdx} className="series-group" style={{ borderLeftColor: color }}>
              <div className="series-label" style={{ color }}>Серия {originalIdx + 1}</div>
              {run.map(id => (
                <RowCard key={id} row={state.rows[id]} keyIndex={state.keyIndex}
                         highlight={state.highlights?.includes(id)} />
              ))}
            </div>
          );
        })}
      </div>
    );
  }

  return (
    <div className="row-list">
      {ids.map(id => (
        <RowCard key={id} row={state.rows[id]} keyIndex={state.keyIndex}
                 highlight={highlightAll || state.highlights?.includes(id)} />
      ))}
    </div>
  );
}

export default function ExternalSort() {
  const [rowsCount, setRowsCount] = useState(12);
  const [colsCount, setColsCount] = useState(4);
  const [fileInfo, setFileInfo] = useState(null);
  const [algorithm, setAlgorithm] = useState('natural');
  const [keyIndex, setKeyIndex] = useState(1);
  const [trace, setTrace] = useState(null);
  const [delay, setDelay] = useState(350);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const zonesRef = useRef(null);

  const steps = trace?.steps ?? [];
  const player = usePlayer(steps, delay);
  const step = steps[player.index];
  const state = step?.dataState;

  useLayoutEffect(() => {
    if (!zonesRef.current) return;
    const hl = zonesRef.current.querySelectorAll('.row-card.hl');
    if (hl.length) {
      gsap.fromTo(hl, { scale: 1 }, { scale: 1.07, yoyo: true, repeat: 1, duration: 0.18 });
    }
  }, [step]);

  async function generate() {
    setError(''); setLoading(true);
    try {
      const info = await api.externalGenerate(rowsCount, colsCount);
      setFileInfo(info);
      setKeyIndex(0);
      setTrace(null);
    } catch (e) { setError(e.message); }
    finally { setLoading(false); }
  }

  async function upload(file) {
    if (!file) return;
    setError(''); setLoading(true);
    try {
      const info = await api.upload(file);
      setFileInfo(info);
      setKeyIndex(0);
      setTrace(null);
    } catch (e) { setError(e.message); }
    finally { setLoading(false); }
  }

  async function run() {
    if (!fileInfo) return;
    setError(''); setLoading(true);
    try {
      const data = await api.externalTrace(fileInfo.fileId, algorithm, keyIndex);
      setTrace(data);
    } catch (e) { setError(e.message); }
    finally { setLoading(false); }
  }

  return (
    <div className="module">
      <section className="settings">
        <label>Строк: <b>{rowsCount}</b>
          <input type="range" min="4" max="40" value={rowsCount}
                 onChange={e => setRowsCount(Number(e.target.value))} />
        </label>
        <label>Колонок: <b>{colsCount}</b>
          <input type="range" min="2" max="6" value={colsCount}
                 onChange={e => setColsCount(Number(e.target.value))} />
        </label>
        <button className="primary" onClick={generate} disabled={loading}>Сгенерировать файл</button>

        <label className="upload">
          📎 Загрузить CSV/TXT
          <input type="file" accept=".csv,.txt" onChange={e => upload(e.target.files[0])} />
        </label>

        <label>Алгоритм
          <select value={algorithm} onChange={e => setAlgorithm(e.target.value)}>
            <option value="direct">Прямое слияние</option>
            <option value="natural">Естественное слияние</option>
            <option value="multiway">Многопутевое слияние (k=3)</option>
          </select>
        </label>

        <label>Ключ сортировки
          <select value={keyIndex} onChange={e => setKeyIndex(Number(e.target.value))}
                  disabled={!fileInfo}>
            {(fileInfo?.columns ?? []).map((c, i) => (
              <option key={i} value={i}>{c}</option>
            ))}
          </select>
        </label>

        <button onClick={run} disabled={!fileInfo || loading}>▶ Сортировать</button>

        {fileInfo && (
          <a className="download" href={api.downloadUrl(fileInfo.fileId)}>
            ⬇ Скачать отсортированный файл
          </a>
        )}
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
        <div className="viz-panel ext-zones" ref={zonesRef}>
          {state ? (
            <>
              <div className="zone disk">
                <h4>💾 Диск ({state.disk.length} файлов)</h4>
                <div className="zone-body">
                  {state.disk.map((f, i) => (
                    <div className="file-box" key={i}>
                      <div className="file-name">{f.name} · {f.ids.length} стр.</div>
                      <RowList ids={f.ids} state={state} runs={f.runs} runIndices={f.runIndices} />
                    </div>
                  ))}
                </div>
              </div>

              <div className="zone memory">
                <h4>🧠 Оперативная память</h4>
                <div className="zone-body">
                  {state.memory.length === 0 && <div className="empty">буферы пусты</div>}
                  {state.memory.map((m, i) => (
                    <div className="file-box mem" key={i}>
                      <div className="file-name">{m.name}</div>
                      <RowList ids={m.ids} state={state} runs={m.runs} runIndices={m.runIndices} />
                    </div>
                  ))}
                </div>
              </div>

              <div className="zone output">
                <h4>📄 Выходной файл</h4>
                <div className="zone-body">
                  <RowList ids={state.output} state={state} runs={state.outputRuns} />
                </div>
              </div>
            </>
          ) : <div className="placeholder">Сгенерируйте или загрузите файл</div>}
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
        ) : 'Описание операций ввода-вывода появится здесь.'}
      </div>

    </div>
  );
}